using System.Runtime.InteropServices;
using Desky.Pet;

namespace Desky.Interop;

/// <summary>
/// Llamadas a Win32. La app es "per-monitor DPI aware" (ver app.manifest), así que todas
/// estas funciones trabajan en píxeles físicos, sin conversiones con las unidades de WPF.
/// </summary>
internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data);

    const uint SWP_NOSIZE = 0x0001;
    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_NOACTIVATE = 0x0010;
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TRANSPARENT = 0x00000020;
    const int WS_EX_TOOLWINDOW = 0x00000080;
    const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    static extern IntPtr BeginDeferWindowPos(int numWindows);

    [DllImport("user32.dll")]
    static extern IntPtr DeferWindowPos(IntPtr info, IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool EndDeferWindowPos(IntPtr info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetWindowLong(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    static extern int SetWindowLong(IntPtr hWnd, int index, int value);

    [DllImport("user32.dll")]
    static extern uint GetDpiForSystem();

    const int WM_DPICHANGED = 0x02E0;

    /// <summary>Escalado del monitor principal (1.0 = 100 %, 1.25 = 125 %…).</summary>
    public static double SystemDpiScale() => GetDpiForSystem() / 96.0;

    /// <summary>
    /// Al pasar a un monitor con otro escalado, Windows propone mover y redimensionar la ventana
    /// (y WPF lo hace). Para las mascotas eso la haría rebotar en el borde, así que se le dice
    /// que se quede exactamente donde está y con el mismo tamaño en píxeles.
    /// </summary>
    public static void KeepRectOnDpiChange(System.Windows.Window window)
    {
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(window).Handle);
        source?.AddHook((IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            if (msg == WM_DPICHANGED && GetWindowRect(hWnd, out var current))
                Marshal.StructureToPtr(current, lParam, false);   // rectángulo "sugerido" = el actual
            return IntPtr.Zero;
        });
    }

    public static Vec CursorPosition() =>
        GetCursorPos(out var p) ? new Vec(p.X, p.Y) : default;

    /// <summary>Todos los monitores, con su área completa y su área de trabajo.</summary>
    public static ScreenLayout GetScreenLayout()
    {
        var displays = new List<Display>();
        MonitorEnumProc callback = (IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data) =>
        {
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(monitor, ref info))
                displays.Add(new Display(ToArea(info.rcMonitor), ToArea(info.rcWork)));
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return new ScreenLayout(displays);
    }

    /// <summary>Tamaño real de la ventana en píxeles físicos.</summary>
    public static (int Width, int Height) WindowSize(IntPtr hWnd) =>
        GetWindowRect(hWnd, out var r) ? (r.Right - r.Left, r.Bottom - r.Top) : (0, 0);

    /// <summary>Mueve la ventana sin cambiar su tamaño, su orden ni activarla.</summary>
    public static void MoveWindow(IntPtr hWnd, int x, int y) =>
        SetWindowPos(hWnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);

    /// <summary>
    /// Mueve varias ventanas de una sola vez. Con muchos gatos es bastante más barato que moverlas
    /// una a una (con 12 gatos en marcha, unos 2,5 ms por fotograma en lugar de 8,5), así que el
    /// reloj no se retrasa. Si el lote falla, se mueven una a una.
    /// </summary>
    public static void MoveWindows(IReadOnlyList<(IntPtr Handle, int X, int Y)> moves)
    {
        if (moves.Count == 0) return;
        IntPtr info = BeginDeferWindowPos(moves.Count);
        foreach (var (hWnd, x, y) in moves)
        {
            if (info == IntPtr.Zero) break;
            info = DeferWindowPos(info, hWnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        }
        if (info != IntPtr.Zero && EndDeferWindowPos(info)) return;
        foreach (var (hWnd, x, y) in moves) MoveWindow(hWnd, x, y);
    }

    /// <summary>Evita que la ventana aparezca en Alt+Tab.</summary>
    public static void HideFromAltTab(IntPtr hWnd) => AddExStyle(hWnd, WS_EX_TOOLWINDOW);

    /// <summary>Ventana decorativa: no sale en Alt+Tab, no roba el foco y los clics la atraviesan.</summary>
    public static void MakeClickThrough(IntPtr hWnd) =>
        AddExStyle(hWnd, WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT);

    static void AddExStyle(IntPtr hWnd, int style) =>
        SetWindowLong(hWnd, GWL_EXSTYLE, GetWindowLong(hWnd, GWL_EXSTYLE) | style);

    static Area ToArea(RECT r) => new(r.Left, r.Top, r.Right, r.Bottom);

    // ===================== Pantalla completa y ausencia =====================

    [StructLayout(LayoutKind.Sequential)]
    struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

    const int GWL_STYLE = -16;
    const int WS_CAPTION = 0x00C00000;
    const uint MONITOR_DEFAULTTONEAREST = 2;
    const int QUNS_BUSY = 2, QUNS_RUNNING_D3D_FULL_SCREEN = 3, QUNS_PRESENTATION_MODE = 4;

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int maxCount);

    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);

    // Ventanas del propio Windows que cubren la pantalla pero no son "pantalla completa":
    // escritorio, barra de tareas, menú Inicio y búsqueda, paneles, Alt+Tab y Vista de tareas.
    static readonly string[] ShellClasses =
    [
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame",
        "TaskSwitcherWnd", "ForegroundStaging",
    ];

    /// <summary>
    /// ¿Hay un juego, vídeo o presentación a pantalla completa en primer plano? Lo dice Windows
    /// (juegos D3D, modo presentación) o se deduce de la ventana activa: cubre todo su monitor
    /// y no tiene barra de título (una ventana maximizada normal sí la tiene).
    /// </summary>
    public static bool IsFullscreenAppActive()
    {
        if (SHQueryUserNotificationState(out int state) == 0
            && state is QUNS_BUSY or QUNS_RUNNING_D3D_FULL_SCREEN or QUNS_PRESENTATION_MODE)
            return true;

        IntPtr window = GetForegroundWindow();
        if (window == IntPtr.Zero) return false;
        GetWindowThreadProcessId(window, out uint pid);
        if (pid == Environment.ProcessId) return false;

        var className = new System.Text.StringBuilder(64);
        GetClassName(window, className, className.Capacity);
        if (ShellClasses.Contains(className.ToString())) return false;

        if ((GetWindowLong(window, GWL_STYLE) & WS_CAPTION) == WS_CAPTION) return false;
        if (!GetWindowRect(window, out var r)) return false;
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST), ref info)) return false;
        var m = info.rcMonitor;
        return r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom;
    }

    /// <summary>Segundos desde la última vez que tocaste el ratón o el teclado.</summary>
    public static double SecondsSinceLastInput()
    {
        var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        if (!GetLastInputInfo(ref info)) return 0;
        uint now = (uint)Environment.TickCount;
        return unchecked(now - info.dwTime) / 1000.0;   // los dos dan la vuelta a la vez cada ~49 días
    }
}
