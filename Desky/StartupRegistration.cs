using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Microsoft.Win32;

namespace Desky;

/// <summary>
/// "Iniciar con Windows": un acceso directo Desky.lnk en la carpeta Inicio del usuario
/// (shell:startup), sin pedir permisos de administrador. El acceso directo es la fuente de
/// verdad, no settings.json. Se ve y se puede quitar a mano desde esa carpeta, y Windows lo
/// muestra en Administrador de tareas → Aplicaciones de inicio.
/// </summary>
internal static class StartupRegistration
{
    const string ShortcutName = "Desky.lnk";

    // Las versiones anteriores usaban una entrada en el registro; se pasa al acceso directo.
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunValueName = "Desky";

    static string ExePath => Environment.ProcessPath ?? throw new InvalidOperationException("Ruta del ejecutable desconocida");

    static string StartupFolder => Environment.GetFolderPath(Environment.SpecialFolder.Startup);

    static string ShortcutPath(string? folder) => Path.Combine(folder ?? StartupFolder, ShortcutName);

    /// <summary>¿Hay un acceso directo de inicio que abre este mismo Desky.exe?</summary>
    public static bool IsEnabled(string? folder = null)
    {
        var path = ShortcutPath(folder);
        if (!File.Exists(path)) return false;
        var target = ReadShortcutTarget(path);
        return target != null && string.Equals(Path.GetFullPath(target), ExePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Crea (o rehace, apuntando a este exe) o borra el acceso directo de inicio.</summary>
    public static void SetEnabled(bool enabled, string? folder = null)
    {
        var path = ShortcutPath(folder);
        if (enabled)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteShortcut(path, ExePath);
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
        if (folder == null) RemoveRunValue();
    }

    /// <summary>
    /// Si una versión anterior dejó la entrada del registro apuntando a este exe, la cambia por
    /// el acceso directo. Una entrada que abre otra copia de Desky no se toca.
    /// </summary>
    public static void MigrateFromRegistry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            if (key?.GetValue(RunValueName) is not string command
                || !command.Contains(ExePath, StringComparison.OrdinalIgnoreCase)) return;
            SetEnabled(true);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            // Si no se puede, se queda como estaba: Desky seguirá arrancando con Windows.
        }
    }

    static void RemoveRunValue()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(RunValueName, throwOnMissingValue: false);
    }

    // --- Accesos directos (.lnk) con IShellLink, la interfaz de Windows para crearlos y leerlos ---
    // Los errores COM se convierten en IOException para que quien llama los trate como cualquier
    // otro fallo al escribir un archivo.

    static void WriteShortcut(string path, string target)
    {
        var link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(target);
            link.SetWorkingDirectory(Path.GetDirectoryName(target)!);
            link.SetIconLocation(target, 0);
            link.SetDescription("Desky");
            ((IPersistFile)link).Save(path, true);
        }
        catch (COMException ex) { throw new IOException(ex.Message, ex); }
        finally { Marshal.ReleaseComObject(link); }
    }

    static string? ReadShortcutTarget(string path)
    {
        var link = (IShellLinkW)new ShellLink();
        try
        {
            ((IPersistFile)link).Load(path, 0);
            var target = new StringBuilder(1024);
            link.GetPath(target, target.Capacity, IntPtr.Zero, SLGP_RAWPATH);
            return target.Length > 0 ? target.ToString() : null;
        }
        catch (COMException) { return null; }   // acceso directo dañado: como si no estuviera
        finally { Marshal.ReleaseComObject(link); }
    }

    const uint SLGP_RAWPATH = 0x4;

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink;

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }
}
