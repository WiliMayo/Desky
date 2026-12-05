using Microsoft.Win32;

namespace Desky;

/// <summary>
/// "Iniciar con Windows": una entrada en HKCU\...\Run (solo para tu usuario, sin pedir permisos
/// de administrador). El registro es la fuente de verdad, no settings.json.
/// </summary>
internal static class StartupRegistration
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "Desky";

    static string ExePath => Environment.ProcessPath ?? throw new InvalidOperationException("Ruta del ejecutable desconocida");

    public static bool IsEnabled(string keyPath = RunKey)
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(ValueName) is string command
               && command.Contains(ExePath, StringComparison.OrdinalIgnoreCase);
    }

    public static void SetEnabled(bool enabled, string keyPath = RunKey)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath);
        if (enabled) key.SetValue(ValueName, $"\"{ExePath}\"");
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
