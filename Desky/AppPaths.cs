using System.IO;

namespace Desky;

/// <summary>
/// Dónde guarda Desky sus archivos: en %AppData%\Desky (ajustes, pieles propias y registro de
/// errores). Así Desky.exe puede estar en cualquier carpeta sin dejar nada a su lado. Si no se
/// puede escribir, Desky funciona igual pero avisa (ver <see cref="PetManager.SaveSettings"/>).
/// </summary>
public static class AppPaths
{
    public static string DataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Desky");

    /// <summary>La carpeta de Desky.exe: hasta la versión 0.1.1 los archivos se guardaban aquí.</summary>
    public static string ExeFolder { get; } = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");
    public static string SkinsFolder => Path.Combine(DataFolder, "Pieles");
    public static string ErrorLog => Path.Combine(DataFolder, "error.log");

    /// <summary>
    /// Se trae lo que las versiones anteriores guardaban junto a Desky.exe: los ajustes, si son más
    /// recientes que los de %AppData% (o allí no hay), y las pieles propias, si en %AppData% aún no
    /// hay carpeta de pieles. Copia, no mueve: lo de junto al exe se queda como estaba.
    /// </summary>
    public static void MigrateFromExeFolder()
    {
        try
        {
            string oldSettings = Path.Combine(ExeFolder, "settings.json");
            if (File.Exists(oldSettings) && (!File.Exists(SettingsFile)
                || File.GetLastWriteTimeUtc(oldSettings) > File.GetLastWriteTimeUtc(SettingsFile)))
            {
                Directory.CreateDirectory(DataFolder);
                File.Copy(oldSettings, SettingsFile, overwrite: true);
            }

            string oldSkins = Path.Combine(ExeFolder, "Pieles");
            if (!Directory.Exists(SkinsFolder) && Directory.Exists(oldSkins))
                CopyFolder(oldSkins, SkinsFolder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si no se puede copiar, se empieza de cero en %AppData%.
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
