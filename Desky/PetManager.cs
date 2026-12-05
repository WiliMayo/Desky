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

    static readonly (string Label, int Scale)[] Sizes =
        [("Pequeño", 1), ("Normal", 2), ("Grande", 3), ("Enorme", 4)];

    static readonly (string Label, double Speed)[] Speeds =
        [("Lenta", 1.5), ("Normal", 2.5), ("Rápida", 4.0)];

    public static readonly (string Label, Behavior Behavior)[] Behaviors =
    [
        ("Natural (a ratos te sigue, a ratos pasea)", Behavior.Natural),
        ("Seguir siempre el cursor", Behavior.Follow),
        ("Pasear por la pantalla", Behavior.Wander),
    ];

    readonly List<PetWindow> pets = [];
    readonly DispatcherTimer timer;
    readonly Stopwatch clock = new();
    double screensAge;
    TrayIcon? tray;
    SettingsWindow? settingsWindow;

    public PetManager()
    {
        Settings = AppSettings.Load();
        Screens = NativeMethods.GetScreenLayout();
        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Step();
    }

    public AppSettings Settings { get; }
    public SkinLibrary Skins { get; } = new();
    public ScreenLayout Screens { get; private set; }
    public IReadOnlyList<PetWindow> Pets => pets;
    public bool PetsVisible { get; private set; } = true;
    public bool AllPaused => pets.All(p => p.Brain.Paused);

    public void Start()
    {
        foreach (var petSettings in Settings.Pets) CreatePet(petSettings, spawnAt: null);
        tray = new TrayIcon(this);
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

        var cursor = NativeMethods.CursorPosition();
        bool bedtime = Settings.Sleep.IsBedtime(TimeOnly.FromDateTime(DateTime.Now));
        foreach (var pet in pets) pet.Step(dt, cursor, Screens, bedtime);
    }

    // ===================== Mascotas =====================

    PetWindow CreatePet(PetSettings petSettings, Vec? spawnAt)
    {
        var pet = new PetWindow(this, petSettings, pets.Count, spawnAt);
        pets.Add(pet);
        if (PetsVisible) pet.Show();
        return pet;
    }

    public void AddPet(string skin)
    {
        if (pets.Count >= AppSettings.MaxPets) return;
        ShowAll();

        // Aparece en un sitio al azar del monitor donde está el cursor, y saluda.
        var area = Screens.WorkAreaAt(NativeMethods.CursorPosition());
        var spot = new Vec(area.Left + Random.Shared.NextDouble() * Math.Max(0, area.Width - 128),
                           area.Top + Random.Shared.NextDouble() * Math.Max(0, area.Height - 128));

        var petSettings = new PetSettings { Skin = skin };
        Settings.Pets.Add(petSettings);
        CreatePet(petSettings, spot).Greet();
        SaveSettings();
    }

    public void RemovePet(PetWindow pet)
    {
        if (pets.Count <= 1 || !pets.Remove(pet)) return;
        Settings.Pets.Remove(pet.Settings);
        pet.CloseForGood();
        for (int i = 0; i < pets.Count; i++) pets[i].Brain.Slot = i;   // sin huecos alrededor del cursor
        SaveSettings();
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
        foreach (var pet in pets) pet.Show();
        clock.Restart();
    }

    void HideAll()
    {
        PetsVisible = false;
        foreach (var pet in pets) pet.HidePet();
    }

    // ===================== Ajustes =====================

    /// <summary>Aplica a todas las mascotas los ajustes globales y los guarda.</summary>
    public void ApplySettings()
    {
        foreach (var pet in pets) pet.ApplyAppSettings(Settings);
        SaveSettings();
    }

    public void SaveSettings()
    {
        foreach (var pet in pets) pet.StoreState();
        Settings.Save();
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
            string folder = SkinLibrary.EnsureCustomFolder();
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show($"No se pudo abrir la carpeta de pieles:\n{ex.Message}", "Desky");
        }
    }

    bool exiting;

    public void Exit()
    {
        if (exiting) return;   // p. ej. Windows pidiendo cerrar varias mascotas a la vez
        exiting = true;
        timer.Stop();
        SaveSettings();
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

        if (pet is not null)
        {
            items.Add(Item(pet.Brain.Paused ? "Seguir" : "Quedarse quieta", () =>
            {
                pet.SetPaused(!pet.Brain.Paused);
                SaveSettings();
            }));

            var skinMenu = new Forms.ToolStripMenuItem("Piel");
            foreach (var skin in Skins.Names)
                skinMenu.DropDownItems.Add(Item(skin, () => { pet.SetSkin(skin); SaveSettings(); },
                    check: skin.Equals(pet.Settings.Skin, StringComparison.OrdinalIgnoreCase)));
            skinMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            skinMenu.DropDownItems.Add(Item("Abrir carpeta de pieles propias…", OpenSkinsFolder));
            items.Add(skinMenu);

            items.Add(Item("Quitar esta mascota", () => RemovePet(pet), enabled: pets.Count > 1));
            items.Add(new Forms.ToolStripSeparator());
        }
        else
        {
            items.Add(Item(AllPaused ? "Reanudar todas" : "Pausar todas", TogglePauseAll, enabled: PetsVisible));
        }

        var addMenu = new Forms.ToolStripMenuItem("Añadir mascota") { Enabled = pets.Count < AppSettings.MaxPets };
        foreach (var skin in Skins.Names) addMenu.DropDownItems.Add(Item(skin, () => AddPet(skin)));
        items.Add(addMenu);

        items.Add(SubMenu("Comportamiento", Behaviors, b => b.Label, b => Settings.Behavior == b.Behavior,
            b => Settings.Behavior = b.Behavior));
        items.Add(SubMenu("Tamaño", Sizes, s => s.Label, s => Settings.Scale == s.Scale,
            s => Settings.Scale = s.Scale));
        items.Add(SubMenu("Velocidad", Speeds, s => s.Label, s => Math.Abs(Settings.Speed - s.Speed) < 0.01,
            s => Settings.Speed = s.Speed));

        items.Add(Item("Siempre encima", () => { Settings.Topmost = !Settings.Topmost; ApplySettings(); },
            check: Settings.Topmost));
        items.Add(Item("Bocadillos", () => { Settings.ShowBubbles = !Settings.ShowBubbles; ApplySettings(); },
            check: Settings.ShowBubbles));
        items.Add(Item("Iniciar con Windows", ToggleStartWithWindows, check: StartupRegistration.IsEnabled()));
        items.Add(Item("Ajustes…", OpenSettings));
        items.Add(new Forms.ToolStripSeparator());
        items.Add(Item(PetsVisible ? "Ocultar" : "Mostrar", ToggleVisible));
        items.Add(Item("Cerrar Desky", Exit));
    }

    void ToggleStartWithWindows()
    {
        try
        {
            StartupRegistration.SetEnabled(!StartupRegistration.IsEnabled());
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            MessageBox.Show($"No se pudo cambiar el inicio con Windows:\n{ex.Message}", "Desky");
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
