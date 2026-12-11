using System.IO;

namespace Desky;

/// <summary>
/// Dónde guarda Desky sus archivos: siempre en la misma carpeta que Desky.exe (ajustes, pieles
/// propias y registro de errores). Si esa carpeta no deja escribir, Desky funciona igual pero
/// avisa de que no puede guardar (ver <see cref="PetManager.SaveSettings"/>).
/// </summary>
public static class AppPaths
{
    /// <summary>La carpeta que se usaba antes; solo se lee una vez, para traerse lo que hubiera.</summary>
    public static string LegacyFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Desky");

    public static string DataFolder { get; } = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");
    public static string SkinsFolder => Path.Combine(DataFolder, "Pieles");
    public static string ErrorLog => Path.Combine(DataFolder, "error.log");

    /// <summary>
    /// La primera vez que Desky arranca en su carpeta nueva, se trae los ajustes y las pieles
    /// propias de %AppData%\Desky. Copia, no mueve: lo de %AppData% se queda como estaba.
    /// </summary>
    public static void MigrateFromLegacy()
    {
        try
        {
            string oldSettings = Path.Combine(LegacyFolder, "settings.json");
            if (!File.Exists(SettingsFile) && File.Exists(oldSettings))
                File.Copy(oldSettings, SettingsFile);

            string oldSkins = Path.Combine(LegacyFolder, "Pieles");
            if (!Directory.Exists(SkinsFolder) && Directory.Exists(oldSkins))
                CopyFolder(oldSkins, SkinsFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si no se puede copiar, se empieza de cero en la carpeta nueva.
        }
    }

    static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string file in Directory.GetFiles(from))
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (string folder in Directory.GetDirectories(from))
            CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
    }
}
