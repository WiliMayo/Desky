using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Desky.Interop;
using Desky.Pet;

namespace Desky;

/// <summary>
/// La ventana de una mascota: dibuja su sprite, la mueve y atiende el ratón.
/// El comportamiento está en <see cref="PetBrain"/>; el reloj y los menús, en <see cref="PetManager"/>.
/// </summary>
public partial class PetWindow : Window
{
    const int SpriteSize = 32;
    const double DragThreshold = 5;   // píxeles que hay que mover el ratón para que cuente como arrastre

    readonly PetManager manager;
    readonly BubbleWindow bubble = new();
    SpriteSet sprites;
    IntPtr hwnd;
    int lastX = int.MinValue, lastY = int.MinValue;
    string? lastSprite;
    Vec? pressedAt;
    bool dragging;

    public PetWindow(PetManager manager, PetSettings settings, int slot, Vec? spawnAt = null)
    {
        InitializeComponent();
        this.manager = manager;
        Settings = settings;
        SpawnAt = spawnAt;
        // El primer gato va a la velocidad elegida; cada gato adicional, un poco más rápido o más lento.
        Brain = new PetBrain { Slot = slot, SpeedVariation = slot == 0 ? 1 : PetBrain.RandomSpeedVariation(Random.Shared) };
        sprites = manager.Skins.Get(settings.Skin);
        sprites.Preload(Animations.AllSprites);
        ApplyAppSettings(manager.Settings);
    }

    public PetSettings Settings { get; }
    public PetBrain Brain { get; }
    Vec? SpawnAt { get; }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.HideFromAltTab(hwnd);
        NativeMethods.KeepRectOnDpiChange(this);
        ApplyScale();

        // Vuelve a donde estaba; si es nueva, donde diga el gestor o al centro del monitor del cursor.
        var cursor = NativeMethods.CursorPosition();
        var screens = manager.Screens;
        Vec start;
        if (Settings.X is int x && Settings.Y is int y) start = new Vec(x, y);
        else if (SpawnAt is Vec spawn) start = spawn;
        else
        {
            var area = screens.WorkAreaAt(cursor);
            start = new Vec((area.Left + area.Right - Brain.Size) / 2, (area.Top + area.Bottom - Brain.Size) / 2);
        }
        Brain.Reset(start, cursor, screens);   // si ese monitor ya no existe, la mete en el más cercano
        Brain.SetPaused(Settings.Paused, cursor);
        Render();

        bubble.Owner = this;   // el bocadillo siempre por encima de su mascota
    }

    // ===================== Ajustes =====================

    public void ApplyAppSettings(AppSettings s)
    {
        Topmost = s.Topmost;
        bubble.Topmost = s.Topmost;
        Brain.SpeedBodiesPerSecond = s.Speed;
        Brain.Behavior = s.Behavior;
        Brain.BedCorner = s.Sleep.Corner;
        if (!s.ShowBubbles) bubble.HideNow();
        if (hwnd != IntPtr.Zero) ApplyScale();
    }

    public void SetSkin(string name)
    {
        Settings.Skin = name;
        sprites = manager.Skins.Get(name);
        sprites.Preload(Animations.AllSprites);
        lastSprite = null;
        Render();
    }

    bool dpiChanged;

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ApplyScale(newDpi);
        // Por si algo movió la ventana al cruzar a otro monitor: AfterMove la vuelve a colocar
        // donde dice la mascota. Suele ocurrir mientras se mueven las ventanas.
        dpiChanged = true;
        lastX = int.MinValue;
    }

    void ApplyScale() => ApplyScale(VisualTreeHelper.GetDpi(this));

    /// <summary>
    /// Elige un tamaño que sea un múltiplo entero de 32 en píxeles físicos, para que el pixel art
    /// se vea nítido. El tamaño sale del escalado del monitor principal y es el mismo en todos:
    /// si cambiara al cruzar a un monitor con otro escalado, la ventana podría quedar rebotando
    /// en el borde (con un tamaño su centro cae en un monitor; con el otro, en el vecino).
    /// Redondea hacia abajo: al 125 % los tamaños quedan en 32, 64, 96 y 160 px, todos distintos.
    /// </summary>
    void ApplyScale(DpiScale dpi)
    {
        double systemScale = NativeMethods.SystemDpiScale();
        int factor = Math.Max(1, (int)Math.Floor(manager.Settings.Scale * systemScale + 0.01));
        int pixels = SpriteSize * factor;
        PetImage.Width = pixels / dpi.DpiScaleX;
        PetImage.Height = pixels / dpi.DpiScaleY;
        Brain.Size = pixels;
    }

    // ===================== Cada fotograma =====================

    /// <summary>
    /// Un fotograma: piensa, cambia el dibujo y apunta en <paramref name="moves"/> adónde hay que
    /// mover su ventana y la de su bocadillo (las mueve PetManager, todas a la vez).
    /// </summary>
    public void Step(double dt, Vec cursor, ScreenLayout screens, bool bedtime, bool away, IReadOnlyList<PetBrain> friends,
        List<(IntPtr Handle, int X, int Y)> moves)
    {
        if (!IsVisible) return;

        if (pressedAt is Vec pressed && !dragging && (cursor - pressed).Length > DragThreshold)
        {
            dragging = true;
            Brain.BeginDrag(pressed);
        }

        Brain.Update(dt, cursor, screens, bedtime, away, friends);
        Render(moves);

        if (Brain.TakeSpeech() is string text && manager.Settings.ShowBubbles) bubble.Say(text);
        bubble.PlaceNear(lastX, lastY, (int)Brain.Size, screens.DisplayAt(new Vec(lastX, lastY)).Bounds, moves);
    }

    /// <summary>
    /// Después de mover las ventanas: si al moverla cambió de monitor (y de escalado), su tamaño
    /// cambió y se coloca otra vez, ya con el tamaño nuevo, donde dice la mascota.
    /// </summary>
    public void AfterMove()
    {
        if (!dpiChanged || !IsVisible) return;
        dpiChanged = false;
        int x = (int)Math.Round(Brain.Position.X);
        int y = (int)Math.Round(Brain.Position.Y);
        NativeMethods.MoveWindow(hwnd, x, y);
        if (!dpiChanged) (lastX, lastY) = (x, y);   // si vuelve a cambiar, se reintenta en el siguiente fotograma
        dpiChanged = false;
    }

    /// <summary>Fuera del fotograma (al aparecer o al cambiar de piel): se coloca y se dibuja ya.</summary>
    void Render()
    {
        var single = new List<(IntPtr Handle, int X, int Y)>(1);
        Render(single);
        NativeMethods.MoveWindows(single);
        AfterMove();
    }

    void Render(List<(IntPtr Handle, int X, int Y)> moves)
    {
        int x = (int)Math.Round(Brain.Position.X);
        int y = (int)Math.Round(Brain.Position.Y);
        if (x != lastX || y != lastY)
        {
            moves.Add((hwnd, x, y));
            (lastX, lastY) = (x, y);
        }

        if (Brain.Sprite != lastSprite)
        {
            lastSprite = Brain.Sprite;
            PetImage.Source = sprites[lastSprite];
        }
    }

    // ===================== Mostrar, ocultar, guardar =====================

    public void SetPaused(bool paused) => Brain.SetPaused(paused, NativeMethods.CursorPosition());

    public void Greet() => Brain.Greet();

    public void HidePet()
    {
        bubble.HideNow();
        Hide();
    }

    /// <summary>Copia a los ajustes lo que hay que recordar (posición y pausa).</summary>
    public void StoreState()
    {
        Settings.Paused = Brain.Paused;
        if (lastX != int.MinValue)
        {
            Settings.X = lastX;
            Settings.Y = lastY;
        }
    }

    /// <summary>Cierra esta ventana sin cerrar Desky (al quitar una mascota o al salir).</summary>
    public void CloseForGood()
    {
        closingForGood = true;
        Close();
    }

    bool closingForGood;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Alt+F4 sobre una mascota (o Windows pidiendo cerrarla) cierra Desky entera, guardando antes.
        if (!closingForGood)
        {
            e.Cancel = true;
            Dispatcher.BeginInvoke(manager.Exit);
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        bubble.Close();
        base.OnClosed(e);
    }

    // ===================== Ratón =====================
    // Clic: pausa o reanuda. Mantener pulsado y mover: arrastrar. Clic derecho: menú.

    void PetImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        pressedAt = NativeMethods.CursorPosition();
        PetImage.CaptureMouse();
        e.Handled = true;
    }

    void PetImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        bool wasDrag = dragging;
        FinishPress();
        if (!wasDrag) Brain.Poke(NativeMethods.CursorPosition());
        manager.SaveSettings();
        e.Handled = true;
    }

    void PetImage_LostMouseCapture(object sender, MouseEventArgs e) => FinishPress();

    void FinishPress()
    {
        if (pressedAt is null) return;
        pressedAt = null;
        if (dragging)
        {
            dragging = false;
            Brain.EndDrag(NativeMethods.CursorPosition(), manager.Screens);
        }
        if (PetImage.IsMouseCaptured) PetImage.ReleaseMouseCapture();
    }

    void PetImage_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => manager.ShowMenu(this);
}
