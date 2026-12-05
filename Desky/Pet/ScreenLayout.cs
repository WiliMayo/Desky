namespace Desky.Pet;

/// <summary>Un monitor: su rectángulo completo y el área de trabajo (sin la barra de tareas).</summary>
public sealed record Display(Area Bounds, Area Work);

/// <summary>
/// Los monitores conectados, en píxeles físicos. La mascota puede estar en el área de trabajo
/// de cualquiera de ellos y pasar de uno a otro por donde se tocan.
/// </summary>
public sealed class ScreenLayout
{
    public ScreenLayout(IReadOnlyList<Display> monitors)
    {
        Displays = monitors.Count > 0
            ? monitors
            : [new Display(new Area(0, 0, 1920, 1080), new Area(0, 0, 1920, 1040))];
    }

    public static ScreenLayout Single(Area work) => new([new Display(work, work)]);

    public IReadOnlyList<Display> Displays { get; }

    /// <summary>¿Está el punto en el área de trabajo de algún monitor?</summary>
    public bool InWorkArea(Vec p) => Displays.Any(m => m.Work.Contains(p));

    /// <summary>El monitor que contiene el punto, o el más cercano si está fuera de todos.</summary>
    public Display DisplayAt(Vec p) =>
        Displays.FirstOrDefault(m => m.Bounds.Contains(p))
        ?? Displays.MinBy(m => m.Bounds.DistanceTo(p))!;

    /// <summary>Área de trabajo del monitor que contiene el punto (o del más cercano).</summary>
    public Area WorkAreaAt(Vec p) => DisplayAt(p).Work;

    /// <summary>
    /// Un sitio al azar para pasear: casi siempre en el monitor donde está,
    /// a veces en otro.
    /// </summary>
    public Vec RandomSpot(Vec from, double size, Random rng)
    {
        Display here = DisplayAt(from);
        Area area = here.Work;
        if (Displays.Count > 1 && rng.NextDouble() < 0.3)
        {
            var others = Displays.Where(d => d != here).ToList();
            area = others[rng.Next(others.Count)].Work;
        }
        double x = area.Left + rng.NextDouble() * Math.Max(0, area.Width - size);
        double y = area.Top + rng.NextDouble() * Math.Max(0, area.Height - size);
        return new Vec(x, y);
    }
}
