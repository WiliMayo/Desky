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
    /// <summary>Píxeles de pantalla por cada píxel del sprite, con el escalado de Windows al 100 %.</summary>
    const int PixelScale = 2;
    const int SpriteSize = 32;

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

        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Step();
    }

    public bool IsPaused => brain.Paused;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.HideFromAltTab(hwnd);
        ApplyScale(VisualTreeHelper.GetDpi(this));

        // Empieza en el centro del monitor donde está el cursor.
        var cursor = NativeMethods.CursorPosition();
        var area = NativeMethods.WorkAreaAt(cursor);
        brain.Reset(new Vec((area.Left + area.Right - brain.Size) / 2,
                            (area.Top + area.Bottom - brain.Size) / 2), cursor);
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

    /// <summary>
    /// Elige un tamaño que sea un múltiplo entero de 32 en píxeles físicos,
    /// para que el pixel art se vea nítido con cualquier escalado de Windows.
    /// </summary>
    void ApplyScale(DpiScale dpi)
    {
        int factor = Math.Max(1, (int)Math.Round(PixelScale * dpi.DpiScaleX));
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

    public void TogglePause() => brain.TogglePause(NativeMethods.CursorPosition());

    public void ToggleVisible()
    {
        if (IsVisible)
        {
            timer.Stop();
            Hide();
        }
        else
        {
            Show();
            clock.Restart();
            timer.Start();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();
        tray?.Dispose();
        base.OnClosed(e);
    }

    void PetImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => TogglePause();

    void PetImage_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => tray?.ShowMenuAtCursor();
}
