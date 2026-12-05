using System.IO;
using System.Text.Json;

namespace Desky;

/// <summary>
/// Opciones que se recuerdan entre usos. Se guardan en %AppData%\Desky\settings.json.
/// </summary>
public sealed class UserSettings
{
    public const int MinScale = 1, MaxScale = 4;

    public bool Topmost { get; set; } = true;
    public bool Paused { get; set; }

    /// <summary>Píxeles de pantalla por píxel del sprite, con el escalado de Windows al 100 %.</summary>
    public int Scale { get; set; } = 2;

    /// <summary>Velocidad en "cuerpos" (tamaños de la mascota) por segundo.</summary>
    public double Speed { get; set; } = 2.5;

    /// <summary>Última posición (píxeles físicos, esquina superior izquierda). Null = centrar.</summary>
    public int? X { get; set; }
    public int? Y { get; set; }

    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Desky", "settings.json");

    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Lee los ajustes; si el archivo no existe o está dañado, usa los valores por defecto.</summary>
    public static UserSettings Load()
    {
        UserSettings? settings = null;
        try
        {
            if (File.Exists(FilePath))
                settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(FilePath), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Archivo ilegible: se empieza con los valores por defecto.
        }

        settings ??= new UserSettings();
        settings.Scale = Math.Clamp(settings.Scale, MinScale, MaxScale);
        settings.Speed = double.IsFinite(settings.Speed) ? Math.Clamp(settings.Speed, 0.5, 10) : 2.5;
        return settings;
    }

    /// <summary>Guarda los ajustes. Un fallo al escribir no debe cerrar la app, así que se ignora.</summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Se escribe a un temporal y luego se reemplaza, para no dejar el archivo a medias.
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
