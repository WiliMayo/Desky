using System.Windows.Media.Imaging;

namespace Desky.Pet;

/// <summary>Carga los PNG de la carpeta Resources (incrustados en el .exe) y los guarda en caché.</summary>
public sealed class SpriteLibrary
{
    readonly Dictionary<string, BitmapSource> cache = new(StringComparer.OrdinalIgnoreCase);

    public BitmapSource this[string name]
    {
        get
        {
            if (!cache.TryGetValue(name, out var image))
            {
                image = Load(name);
                cache[name] = image;
            }
            return image;
        }
    }

    /// <summary>Carga todo al inicio, así un nombre mal escrito falla al arrancar y no a mitad de uso.</summary>
    public void Preload(IEnumerable<string> names)
    {
        foreach (var name in names) _ = this[name];
    }

    static BitmapSource Load(string name)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri($"pack://application:,,,/Resources/{name}.png", UriKind.Absolute);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
