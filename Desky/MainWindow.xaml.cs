using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Desky.Interop;
using Desky.Pet;

namespace Desky;

/// <summary>
/// La ventana solo dibuja y conecta con Windows; el comportamiento está en <see cref="PetBrain"/>.
/// </summary>
public partial class MainWindow : Window
{
    const int SpriteSize = 32;

    readonly UserSettings settings = UserSettings.Load();
    readonly SpriteLibrary sprites = new();
    readonly PetBrain brain = new();
    readonly DispatcherTimer timer;
    readonly Stopwatch clock = new();
    TrayIcon? tray;
    IntPtr hwnd;
    int lastX = int.MinValue, lastY = int.MinValue;
    string? lastSprite;

    public MainWindow()
    {
        InitializeComponent();
        sprites.Preload(Animations.AllSprites);

        Topmost = settings.Topmost;
        brain.SpeedBodiesPerSecond = settings.Speed;

        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Step();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.HideFromAltTab(hwnd);
        ApplyScale();

        // Vuelve a donde estaba la última vez; si es la primera, al centro del monitor del cursor.
        var cursor = NativeMethods.CursorPosition();
        Vec start;
        if (settings.X is int x && settings.Y is int y)
        {
            start = new Vec(x, y);
        }
        else
        {
            var screen = NativeMethods.WorkAreaAt(cursor);
            start = new Vec((screen.Left + screen.Right - brain.Size) / 2,
                            (screen.Top + screen.Bottom - brain.Size) / 2);
        }
        // Si ese monitor ya no existe, WorkAreaAt da el más cercano y Reset la mete dentro.
        brain.Reset(start, cursor, NativeMethods.WorkAreaAt(start + new Vec(brain.Size / 2, brain.Size / 2)));
        brain.SetPaused(settings.Paused, cursor);
        Render();

        tray = new TrayIcon(this);
        clock.Start();
        timer.Start();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        ApplyScale(newDpi);
    }

    void ApplyScale() => ApplyScale(VisualTreeHelper.GetDpi(this));

    /// <summary>
    /// Elige un tamaño que sea un múltiplo entero de 32 en píxeles físicos,
    /// para que el pixel art se vea nítido con cualquier escalado de Windows.
    /// Redondea hacia abajo: al 125 % los tamaños quedan en 32, 64, 96 y 160 px, todos distintos.
    /// </summary>
    void ApplyScale(DpiScale dpi)
    {
        int factor = Math.Max(1, (int)Math.Floor(settings.Scale * dpi.DpiScaleX + 0.01));
        int pixels = SpriteSize * factor;
        PetImage.Width = pixels / dpi.DpiScaleX;
        PetImage.Height = pixels / dpi.DpiScaleY;
        brain.Size = pixels;
    }

    void Step()
    {
        double dt = Math.Min(clock.Elapsed.TotalSeconds, 0.1);  // evita saltos tras una pausa larga
        clock.Restart();

        var cursor = NativeMethods.CursorPosition();
        var center = brain.Position + new Vec(brain.Size / 2, brain.Size / 2);
        brain.Update(dt, cursor, NativeMethods.WorkAreaAt(center));
        Render();
    }

    void Render()
    {
        int x = (int)Math.Round(brain.Position.X);
        int y = (int)Math.Round(brain.Position.Y);
        if (x != lastX || y != lastY)
        {
            NativeMethods.MoveWindow(hwnd, x, y);
            (lastX, lastY) = (x, y);
        }

        if (brain.Sprite != lastSprite)
        {
            lastSprite = brain.Sprite;
            PetImage.Source = sprites[lastSprite];
        }
    }

    // ===================== Acciones (las usan el ratón y el menú) =====================

    public bool IsPaused => brain.Paused;

    public void TogglePause()
    {
        brain.TogglePause(NativeMethods.CursorPosition());
        SaveSettings();
    }

    public void ToggleTopmost()
    {
        Topmost = !Topmost;
        SaveSettings();
    }

    /// <summary>Tamaño: píxeles de pantalla por píxel del sprite (1 a 4).</summary>
    public int PetScale
    {
        get => settings.Scale;
        set
        {
            settings.Scale = Math.Clamp(value, UserSettings.MinScale, UserSettings.MaxScale);
            ApplyScale();
            SaveSettings();
        }
    }

    public double PetSpeed
    {
        get => settings.Speed;
        set
        {
            settings.Speed = value;
            brain.SpeedBodiesPerSecond = value;
            SaveSettings();
        }
    }

    public void ToggleVisible()
    {
        if (IsVisible) HidePet();
        else ShowPet();
    }

    public void ShowPet()
    {
        if (IsVisible) return;
        Show();
        clock.Restart();
        timer.Start();
    }

    void HidePet()
    {
        timer.Stop();
        Hide();
    }

    public void SaveSettings()
    {
        settings.Topmost = Topmost;
        settings.Paused = brain.Paused;
        if (lastX != int.MinValue)
        {
            settings.X = lastX;
            settings.Y = lastY;
        }
        settings.Save();
    }

    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();
        SaveSettings();
        tray?.Dispose();
        base.OnClosed(e);
    }

    void PetImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => TogglePause();

    void PetImage_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => tray?.ShowMenuAtCursor();
}
