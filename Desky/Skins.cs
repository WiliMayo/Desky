using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Desky;

/// <summary>Los sprites de una piel, cargados bajo demanda y guardados en caché.</summary>
public sealed class SpriteSet(Func<string, BitmapSource> load)
{
    readonly Dictionary<string, BitmapSource> cache = new(StringComparer.OrdinalIgnoreCase);

    public BitmapSource this[string name]
    {
        get
        {
            if (!cache.TryGetValue(name, out var image))
            {
                image = load(name);
                cache[name] = image;
            }
            return image;
        }
    }

    /// <summary>Carga todo de una vez, así un nombre mal escrito falla al arrancar y no a mitad de uso.</summary>
    public void Preload(IEnumerable<string> names)
    {
        foreach (var name in names) _ = this[name];
    }
}

/// <summary>
/// Pieles disponibles: las de serie (el gato original recoloreado) y las que pongas en
/// %AppData%\Desky\Pieles\&lt;Nombre&gt;\, con PNG de los mismos nombres que Resources.
/// </summary>
public sealed class SkinLibrary
{
    public const string Default = "Naranja";

    // Colores originales del pelaje y de las rayas; las pieles de serie solo cambian estos dos.
    const uint OriginalFur = 0xFF9E2C, OriginalStripes = 0xE87D00;

    static readonly (string Name, uint Fur, uint Stripes)[] BuiltIns =
    [
        ("Naranja", OriginalFur, OriginalStripes),
        ("Gris", 0xA9ABB6, 0x7E808D),
        ("Negro", 0x4A4A55, 0x2E2E36),
        ("Blanco", 0xF7F4EE, 0xD9D2C4),
        ("Crema", 0xF5D9A0, 0xDCB46E),
        ("Azul", 0x8CBAF2, 0x5F92D9),
    ];

    public static string CustomFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Desky", "Pieles");

    readonly Dictionary<string, SpriteSet> sets = new(StringComparer.OrdinalIgnoreCase);
    readonly SpriteSet original = new(LoadOriginal);
    List<string> customNames = [];

    public SkinLibrary() => Refresh();

    public IReadOnlyList<string> Names => [.. BuiltIns.Select(b => b.Name), .. customNames];

    /// <summary>Vuelve a mirar la carpeta de pieles propias (por si añadiste una).</summary>
    public void Refresh()
    {
        try
        {
            customNames = Directory.Exists(CustomFolder)
                ? Directory.GetDirectories(CustomFolder)
                    .Select(Path.GetFileName)
                    .OfType<string>()
                    .Where(n => !BuiltIns.Any(b => b.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
                    .Order(StringComparer.CurrentCultureIgnoreCase)
                    .ToList()
                : [];
        }
        catch (IOException) { customNames = []; }
        catch (UnauthorizedAccessException) { customNames = []; }
    }

    /// <summary>Los sprites de una piel. Si no existe, devuelve la de serie.</summary>
    public SpriteSet Get(string? name)
    {
        name ??= Default;
        if (sets.TryGetValue(name, out var set)) return set;

        var builtIn = BuiltIns.FirstOrDefault(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (builtIn.Name == Default) set = original;
        else if (builtIn.Name is not null) set = new SpriteSet(n => Recolor(original[n], builtIn.Fur, builtIn.Stripes));
        else if (customNames.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            string folder = Path.Combine(CustomFolder, name);
            set = new SpriteSet(n => LoadCustom(folder, n) ?? original[n]);
        }
        else return Get(Default);

        sets[name] = set;
        return set;
    }

    /// <summary>Crea la carpeta de pieles propias con una explicación, y devuelve su ruta.</summary>
    public static string EnsureCustomFolder()
    {
        Directory.CreateDirectory(CustomFolder);
        string readme = Path.Combine(CustomFolder, "Léeme.txt");
        if (!File.Exists(readme))
        {
            File.WriteAllText(readme,
                """
                Pieles propias de Desky
                =======================

                Crea aquí una carpeta por piel (su nombre es el que verás en el menú)
                y pon dentro PNG de 32x32 con los mismos nombres que los sprites
                originales: Eko_stand.png, MovDer1.png, Neko_dormido1.png, etc.

                Los sprites que falten se toman del gato naranja original.
                Para ver la piel nueva, vuelve a abrir el menú de Desky.
                """);
        }
        return CustomFolder;
    }

    static BitmapSource LoadOriginal(string name)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri($"pack://application:,,,/Resources/{name}.png", UriKind.Absolute);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }

    static BitmapSource? LoadCustom(string folder, string name)
    {
        string path = Path.Combine(folder, name + ".png");
        if (!File.Exists(path)) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;   // no deja el archivo bloqueado
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return null;   // PNG dañado: se usa el original
        }
    }

    /// <summary>Cambia los dos naranjas del gato original por los colores de la piel.</summary>
    static BitmapSource Recolor(BitmapSource source, uint fur, uint stripes)
    {
        var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int width = bgra.PixelWidth, height = bgra.PixelHeight, stride = width * 4;
        var pixels = new uint[width * height];
        bgra.CopyPixels(pixels, stride, 0);

        for (int i = 0; i < pixels.Length; i++)
        {
            uint alpha = pixels[i] & 0xFF000000;
            uint rgb = pixels[i] & 0x00FFFFFF;
            if (alpha == 0xFF000000 && rgb == OriginalFur) pixels[i] = alpha | fur;
            else if (alpha == 0xFF000000 && rgb == OriginalStripes) pixels[i] = alpha | stripes;
        }

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }
}
