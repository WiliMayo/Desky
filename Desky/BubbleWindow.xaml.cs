using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Desky.Interop;
using Desky.Pet;

namespace Desky;

/// <summary>
/// Bocadillo de texto ("¡Miau!") que aparece junto a una mascota unos segundos.
/// Los clics lo atraviesan y nunca roba el foco.
/// </summary>
public partial class BubbleWindow : Window
{
    static readonly TimeSpan ShowFor = TimeSpan.FromSeconds(3);

    // Dónde cae la punta del piquito, en unidades de WPF desde el borde izquierdo del bocadillo.
    const double TailTipX = 3 + 16 + 5;

    readonly DispatcherTimer hideTimer;
    IntPtr hwnd;
    bool above = true;

    public BubbleWindow()
    {
        InitializeComponent();
        hideTimer = new DispatcherTimer { Interval = ShowFor };
        hideTimer.Tick += (_, _) => HideNow();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.MakeClickThrough(hwnd);
        NativeMethods.KeepRectOnDpiChange(this);
    }

    public void Say(string text)
    {
        Message.Text = text;
        if (!IsVisible) Show();
        hideTimer.Stop();
        hideTimer.Start();
    }

    public void HideNow()
    {
        hideTimer.Stop();
        if (IsVisible) Hide();
    }

    /// <summary>
    /// Coloca el bocadillo encima de la mascota (o debajo si no cabe), con el piquito
    /// apuntando a su cabeza y sin salirse del monitor.
    /// </summary>
    public void PlaceNear(int petX, int petY, int petSize, Area screen, List<(IntPtr Handle, int X, int Y)> moves)
    {
        if (!IsVisible || hwnd == IntPtr.Zero) return;

        var (width, height) = NativeMethods.WindowSize(hwnd);
        double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int tip = (int)Math.Round(TailTipX * dpi);

        bool fitsAbove = petY - height >= screen.Top;
        if (fitsAbove != above)
        {
            above = fitsAbove;
            TailDown.Visibility = above ? Visibility.Visible : Visibility.Collapsed;
            TailUp.Visibility = above ? Visibility.Collapsed : Visibility.Visible;
            return;   // cambia de tamaño; se coloca en el siguiente fotograma
        }

        int x = petX + petSize / 2 - tip;
        int y = above ? petY - height + (int)(4 * dpi) : petY + petSize - (int)(4 * dpi);
        x = (int)Math.Clamp(x, screen.Left, Math.Max(screen.Left, screen.Right - width));
        moves.Add((hwnd, x, y));
    }
}
