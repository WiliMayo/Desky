using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Desky.Interop;
using Desky.Pet;
using Forms = System.Windows.Forms;

namespace Desky;

/// <summary>
/// Dueño de todas las mascotas: un único reloj las mueve a todas, guarda los ajustes,
/// y arma los menús de la bandeja y del clic derecho.
/// </summary>
public sealed class PetManager
{
    const double ScreenRefreshSeconds = 2;   // cada cuánto se vuelven a leer los monitores
    const double FullscreenCheckSeconds = 0.5;
    const double AwayAfterSeconds = 5 * 60;  // sin tocar ratón ni teclado: los gatos se echan la siesta

    // Los nombres de cada opción, en el idioma elegido, están en Strings (SizeNames, SpeedNames…).
    public static readonly int[] Scales = [1, 2, 3, 4];
    static readonly double[] Speeds = [1.5, 2.5, 4.0];
    public static readonly Behavior[] Behaviors = [Behavior.Natural, Behavior.Follow, Behavior.Wander];

    readonly List<PetWindow> pets = [];
    readonly DispatcherTimer timer;
    readonly Stopwatch clock = new();
    double screensAge, fullscreenAge;
    bool fullscreenActive, fullscreenSeen;
    readonly List<PetBrain> brains = [];
    readonly List<(IntPtr Handle, int X, int Y)> moves = [];   // ventanas que hay que mover en este fotograma
    TrayIcon? tray;
    SettingsWindow? settingsWindow;

    public PetManager()
    {
        Settings = AppSettings.Load();
        Strings.Use(Settings.Language);
        Screens = NativeMethods.GetScreenLayout();
        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Step();
    }

    public AppSettings Settings { get; }
    public SkinLibrary Skins { get; } = new();
    public ScreenLayout Screens { get; private set; }
    public IReadOnlyList<PetWindow> Pets => pets;

    /// <summary>Se añadió o quitó un gato, o cambió su piel (p. ej. desde el menú con los ajustes abiertos).</summary>
    public event Action? PetsChanged;
    public bool PetsVisible { get; private set; } = true;
    public bool AllPaused => pets.All(p => p.Brain.Paused);

    public void Start()
    {
        foreach (var petSettings in Settings.Pets) CreatePet(petSettings, spawnAt: null);
        tray = new TrayIcon(this);
        SaveSettings();   // así, si la carpeta de Desky no deja guardar, se avisa al empezar
        clock.Start();
        timer.Start();
    }

    void Step()
    {
        double dt = Math.Min(clock.Elapsed.TotalSeconds, 0.1);  // evita saltos tras una pausa larga
        clock.Restart();

        if ((screensAge += dt) >= ScreenRefreshSeconds)
        {
            screensAge = 0;
            Screens = NativeMethods.GetScreenLayout();   // monitores conectados o barra de tareas movida
        }

        if ((fullscreenAge += dt) >= FullscreenCheckSeconds)
        {
            fullscreenAge = 0;
            // Para esconderse tiene que verse dos veces seguidas (~1 s): así una ventana que
            // aparece un instante no los hace parpadear. Para volver basta con una.
            bool detected = Settings.HideInFullscreen && NativeMethods.IsFullscreenAppActive();
            bool fullscreen = detected && (fullscreenSeen || fullscreenActive);
            fullscreenSeen = detected;
            if (fullscreen != fullscreenActive)
            {
                fullscreenActive = fullscreen;
                SyncVisibility();
            }
        }
        if (fullscreenActive) return;   // escondidos: se quedan quietos hasta que termine

        var cursor = NativeMethods.CursorPosition();
        bool bedtime = Settings.Sleep.IsBedtime(TimeOnly.FromDateTime(DateTime.Now));
        bool away = NativeMethods.SecondsSinceLastInput() >= AwayAfterSeconds;
        brains.Clear();
        foreach (var pet in pets) if (pet.IsVisible) brains.Add(pet.Brain);
        moves.Clear();
        foreach (var pet in pets) pet.Step(dt, cursor, Screens, bedtime, away, brains, moves);
        NativeMethods.MoveWindows(moves);   // todas de una vez: con muchos gatos, mucho más rápido
        foreach (var pet in pets) pet.AfterMove();
    }

    /// <summary>
    /// Muestra u oculta las ventanas según lo que pediste (Ocultar/Mostrar) y si hay algo a
    /// pantalla completa.
    /// </summary>
    void SyncVisibility()
    {
        bool show = PetsVisible && !fullscreenActive;
        foreach (var pet in pets)
        {
            if (show && !pet.IsVisible) pet.Show();
            else if (!show && pet.IsVisible) pet.HidePet();
        }
        clock.Restart();
    }

    // ===================== Mascotas =====================

    PetWindow CreatePet(PetSettings petSettings, Vec? spawnAt)
    {
        var pet = new PetWindow(this, petSettings, pets.Count, spawnAt);
        pets.Add(pet);
        if (PetsVisible && !fullscreenActive) pet.Show();
        return pet;
    }

    public void AddPet(string skin) => ChangePets([], [new NewPet(skin)]);

    public void RemovePet(PetWindow pet) => ChangePets([pet], []);

    /// <summary>
    /// Quita y añade gatos de una vez (desde el menú o desde los ajustes) y guarda. Respeta los
    /// límites: siempre queda al menos uno y nunca hay más de <see cref="AppSettings.MaxPets"/>.
    /// Los que ya no están (quitados mientras tanto desde el menú) se ignoran. También pone los
    /// nombres nuevos (<paramref name="rename"/>) a los gatos que ya estaban.
    /// </summary>
    public void ChangePets(IEnumerable<PetWindow> remove, IEnumerable<NewPet> add,
        IReadOnlyDictionary<PetWindow, string>? rename = null)
    {
        var removing = remove.Where(pets.Contains).Distinct().ToList();
        if (removing.Count >= pets.Count) removing.RemoveRange(0, removing.Count - pets.Count + 1);   // queda uno
        var adding = add.Take(AppSettings.MaxPets - (pets.Count - removing.Count)).ToList();

        bool renamed = false;
        foreach (var (pet, name) in rename ?? new Dictionary<PetWindow, string>())
        {
            string clean = PetSettings.CleanName(name);
            if (!pets.Contains(pet) || pet.Settings.Name == clean) continue;
            pet.Settings.Name = clean;
            renamed = true;
        }
        if (removing.Count == 0 && adding.Count == 0 && !renamed) return;

        foreach (var pet in removing)
        {
            pets.Remove(pet);
            Settings.Pets.Remove(pet.Settings);
            pet.CloseForGood();
        }
        for (int i = 0; i < pets.Count; i++) pets[i].Brain.Slot = i;   // sin huecos en la fila de dormir

        if (adding.Count > 0) ShowAll();
        foreach (var newPet in adding)
        {
            // Aparece en un sitio al azar del monitor donde está el cursor, y saluda.
            var area = Screens.WorkAreaAt(NativeMethods.CursorPosition());
            var spot = new Vec(area.Left + Random.Shared.NextDouble() * Math.Max(0, area.Width - 128),
                               area.Top + Random.Shared.NextDouble() * Math.Max(0, area.Height - 128));
            var petSettings = new PetSettings { Skin = newPet.Skin, Name = PetSettings.CleanName(newPet.Name) };
            Settings.Pets.Add(petSettings);
            CreatePet(petSettings, spot).Greet();
        }

        SaveSettings();
        PetsChanged?.Invoke();
    }

    public void TogglePauseAll()
    {
        bool pause = !AllPaused;
        foreach (var pet in pets) pet.SetPaused(pause);
        SaveSettings();
    }

    public void ToggleVisible()
    {
        if (PetsVisible) HideAll();
        else ShowAll();
    }

    public void ShowAll()
    {
        if (PetsVisible) return;
        PetsVisible = true;
        SyncVisibility();
    }

    void HideAll()
    {
        PetsVisible = false;
        SyncVisibility();
    }

    // ===================== Ajustes =====================

    /// <summary>Aplica a todas las mascotas los ajustes globales y los guarda.</summary>
    public void ApplySettings()
    {
        Strings.Use(Settings.Language);
        foreach (var pet in pets) pet.ApplyAppSettings(Settings);
        SaveSettings();
    }

    bool saveWarningShown;

    /// <param name="quiet">Al salir o al apagar Windows no se muestra ningún aviso.</param>
    public void SaveSettings(bool quiet = false)
    {
        foreach (var pet in pets) pet.StoreState();
        string? error = Settings.Save();
        if (error is null || quiet || saveWarningShown) return;

        // Se avisa una sola vez, después de lo que se esté haciendo (p. ej. un clic en el menú).
        saveWarningShown = true;
        Application.Current.Dispatcher.BeginInvoke(() =>
            MessageBox.Show(string.Format(Strings.Current.SaveFailed, AppPaths.DataFolder, error), "Desky",
                MessageBoxButton.OK, MessageBoxImage.Warning));
    }

    public void OpenSettings()
    {
        if (settingsWindow is null)
        {
            settingsWindow = new SettingsWindow(this);
            settingsWindow.Closed += (_, _) => settingsWindow = null;
            settingsWindow.Show();
        }
        settingsWindow.Activate();
    }

    public static void OpenSkinsFolder()
    {
        try
        {
            string folder = SkinLibrary.EnsureCustomFolder(Strings.Current);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(string.Format(Strings.Current.SkinsFolderFailed, ex.Message), "Desky");
        }
    }

    bool exiting;

    public void Exit()
    {
        if (exiting) return;   // p. ej. Windows pidiendo cerrar varias mascotas a la vez
        exiting = true;
        timer.Stop();
        SaveSettings(quiet: true);
        tray?.Dispose();
        settingsWindow?.Close();
        foreach (var pet in pets.ToList()) pet.CloseForGood();
        Application.Current.Shutdown();
    }

    // ===================== Menús =====================

    public void ShowMenu(PetWindow pet) => tray?.ShowPetMenu(pet);

    /// <summary>
    /// Arma el menú. Con <paramref name="pet"/> (clic derecho sobre una mascota) empieza con
    /// las opciones de esa mascota; luego van las opciones generales, igual que en la bandeja.
    /// </summary>
    public void FillMenu(Forms.ToolStripItemCollection items, PetWindow? pet)
    {
        Skins.Refresh();
        var t = Strings.Current;

        if (pet is not null)
        {
            // Arriba, el nombre del gato (si tiene), para saber de cuál es el menú.
            if (!string.IsNullOrEmpty(pet.Settings.Name))
            {
                items.Add(new Forms.ToolStripLabel(pet.Settings.Name) { Font = new System.Drawing.Font(Forms.Control.DefaultFont, System.Drawing.FontStyle.Bold) });
                items.Add(new Forms.ToolStripSeparator());
            }
            items.Add(Item(pet.Brain.Paused ? t.Follow : t.Stay, () =>
            {
                pet.SetPaused(!pet.Brain.Paused);
                SaveSettings();
            }));

            var skinMenu = new Forms.ToolStripMenuItem(t.Skin);
            foreach (var skin in Skins.Names)
                skinMenu.DropDownItems.Add(Item(t.SkinName(skin), () => { pet.SetSkin(skin); SaveSettings(); PetsChanged?.Invoke(); },
                    check: skin.Equals(pet.Settings.Skin, StringComparison.OrdinalIgnoreCase)));
            skinMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            skinMenu.DropDownItems.Add(Item(t.OpenSkinsFolder, OpenSkinsFolder));
            items.Add(skinMenu);

            items.Add(Item(t.RemovePet, () => RemovePet(pet), enabled: pets.Count > 1));
            items.Add(new Forms.ToolStripSeparator());
        }
        else
        {
            items.Add(Item(AllPaused ? t.ResumeAll : t.PauseAll, TogglePauseAll, enabled: PetsVisible));
        }

        var addMenu = new Forms.ToolStripMenuItem(t.AddPet) { Enabled = pets.Count < AppSettings.MaxPets };
        foreach (var skin in Skins.Names) addMenu.DropDownItems.Add(Item(t.SkinName(skin), () => AddPet(skin)));
        items.Add(addMenu);

        items.Add(SubMenu(t.Behavior, Behaviors, t.BehaviorName, b => Settings.Behavior == b,
            b => Settings.Behavior = b));
        items.Add(SubMenu(t.Size, Scales, s => t.SizeNames[Array.IndexOf(Scales, s)], s => Settings.Scale == s,
            s => Settings.Scale = s));
        items.Add(SubMenu(t.Speed, Speeds, s => t.SpeedNames[Array.IndexOf(Speeds, s)],
            s => Math.Abs(Settings.Speed - s) < 0.01, s => Settings.Speed = s));

        items.Add(Item(t.AlwaysOnTop, () => { Settings.Topmost = !Settings.Topmost; ApplySettings(); },
            check: Settings.Topmost));
        items.Add(Item(t.Bubbles, () => { Settings.ShowBubbles = !Settings.ShowBubbles; ApplySettings(); },
            check: Settings.ShowBubbles));
        items.Add(Item(t.StartWithWindows, ToggleStartWithWindows, check: StartupRegistration.IsEnabled()));
        items.Add(Item(t.SettingsMenu, OpenSettings));
        items.Add(new Forms.ToolStripSeparator());
        items.Add(Item(PetsVisible ? t.Hide : t.Show, ToggleVisible));
        items.Add(Item(t.Exit, Exit));
    }

    void ToggleStartWithWindows()
    {
        try
        {
            StartupRegistration.SetEnabled(!StartupRegistration.IsEnabled());
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            MessageBox.Show(string.Format(Strings.Current.StartupFailed, ex.Message), "Desky");
        }
    }

    Forms.ToolStripMenuItem SubMenu<T>(string title, IEnumerable<T> options, Func<T, string> label,
        Func<T, bool> isCurrent, Action<T> select)
    {
        var menu = new Forms.ToolStripMenuItem(title);
        foreach (var option in options)
            menu.DropDownItems.Add(Item(label(option), () => { select(option); ApplySettings(); }, check: isCurrent(option)));
        return menu;
    }

    static Forms.ToolStripMenuItem Item(string text, Action onClick, bool check = false, bool enabled = true) =>
        new(text, null, (_, _) => onClick()) { Checked = check, Enabled = enabled };
}
