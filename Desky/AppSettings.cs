using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Desky.Pet;

namespace Desky;

/// <summary>Lo que se recuerda de cada mascota.</summary>
public sealed class PetSettings
{
    public string Skin { get; set; } = SkinLibrary.Default;

    /// <summary>Nombre que le pones (vacío = sin nombre). Null = nunca se le puso: el primer gato se llama Desky.</summary>
    public string? Name { get; set; }

    public bool Paused { get; set; }

    public const int MaxNameLength = 24;
    public const string FirstName = "Desky";

    /// <summary>El nombre limpio: sin espacios sobrantes y como mucho <see cref="MaxNameLength"/> letras.</summary>
    public static string CleanName(string? name)
    {
        name = (name ?? "").Trim();
        return name.Length > MaxNameLength ? name[..MaxNameLength].TrimEnd() : name;
    }

    /// <summary>Última posición (píxeles físicos, esquina superior izquierda). Null = la elige la app.</summary>
    public int? X { get; set; }
    public int? Y { get; set; }
}

/// <summary>
/// Opciones que se recuerdan entre usos. Se guardan en settings.json, junto a Desky.exe
/// (ver <see cref="AppPaths"/>).
/// </summary>
public sealed class AppSettings
{
    public const int MinScale = 1, MaxScale = 4, MaxPets = 12;
    public const double MinSpeed = 1, MaxSpeed = 5;

    public Language Language { get; set; } = Language.English;
    public bool Topmost { get; set; } = true;

    /// <summary>Píxeles de pantalla por píxel del sprite, con el escalado de Windows al 100 %.</summary>
    public int Scale { get; set; } = 2;

    /// <summary>Velocidad en "cuerpos" (tamaños de la mascota) por segundo.</summary>
    public double Speed { get; set; } = 2.5;

    public Behavior Behavior { get; set; } = Behavior.Natural;
    public bool ShowBubbles { get; set; } = true;

    /// <summary>Esconder los gatos mientras haya un juego, vídeo o presentación a pantalla completa.</summary>
    public bool HideInFullscreen { get; set; } = true;
    public SleepSchedule Sleep { get; set; } = new();
    public List<PetSettings> Pets { get; set; } = [];

    // Formato de la fase 2 (una sola mascota): se leen para no perder la posición y luego se descartan.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? X { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Y { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Paused { get; set; }

    public static string FilePath => AppPaths.SettingsFile;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Lee los ajustes; si el archivo no existe o está dañado, usa los valores por defecto.</summary>
    public static AppSettings Load()
    {
        AppSettings? settings = null;
        try
        {
            if (File.Exists(FilePath))
                settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            // Archivo ilegible: se empieza con los valores por defecto.
        }

        settings ??= new AppSettings();
        settings.Sanitize();
        return settings;
    }

    void Sanitize()
    {
        Scale = Math.Clamp(Scale, MinScale, MaxScale);
        Speed = double.IsFinite(Speed) ? Math.Clamp(Speed, MinSpeed, MaxSpeed) : 2.5;
        if (!Enum.IsDefined(Behavior)) Behavior = Behavior.Natural;
        if (!Enum.IsDefined(Language)) Language = Language.English;
        Sleep ??= new SleepSchedule();
        if (!Enum.IsDefined(Sleep.Corner)) Sleep.Corner = Corner.BottomRight;
        Pets = (Pets ?? []).Where(p => p is not null).Take(MaxPets).ToList();
        foreach (var pet in Pets) pet.Skin = string.IsNullOrWhiteSpace(pet.Skin) ? SkinLibrary.Default : SkinLibrary.CurrentName(pet.Skin);

        if (Pets.Count == 0)
            Pets.Add(new PetSettings { X = X, Y = Y, Paused = Paused ?? false });
        if (Pets[0].Name is null) Pets[0].Name = PetSettings.FirstName;   // el gato de siempre se llama Desky
        foreach (var pet in Pets) pet.Name = PetSettings.CleanName(pet.Name);
        X = Y = null;
        Paused = null;
    }

    /// <summary>
    /// Guarda los ajustes. Un fallo al escribir no debe cerrar la app: devuelve el motivo
    /// (o null si se guardó bien) para que quien llama decida si avisa.
    /// </summary>
    public string? Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Se escribe a un temporal y luego se reemplaza, para no dejar el archivo a medias.
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temp, FilePath, overwrite: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }
}
