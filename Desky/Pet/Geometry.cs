namespace Desky.Pet;

/// <summary>Un punto o vector en píxeles físicos de pantalla.</summary>
public readonly record struct Vec(double X, double Y)
{
    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec operator *(Vec a, double k) => new(a.X * k, a.Y * k);

    public double Length => Math.Sqrt(X * X + Y * Y);
}

/// <summary>Un rectángulo en píxeles físicos (Right y Bottom no incluidos).</summary>
public readonly record struct Area(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;
    public double Height => Bottom - Top;

    public bool Contains(Vec p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;

    /// <summary>Mueve un cuadrado de lado <paramref name="size"/> (dado por su esquina) para que quede dentro.</summary>
    public Vec ClampSquare(Vec topLeft, double size) => new(
        Math.Clamp(topLeft.X, Left, Math.Max(Left, Right - size)),
        Math.Clamp(topLeft.Y, Top, Math.Max(Top, Bottom - size)));

    /// <summary>Distancia de un punto al rectángulo (0 si está dentro).</summary>
    public double DistanceTo(Vec p)
    {
        double dx = Math.Max(Math.Max(Left - p.X, 0), p.X - Right);
        double dy = Math.Max(Math.Max(Top - p.Y, 0), p.Y - Bottom);
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>Las 8 direcciones en las que puede caminar la mascota.</summary>
public enum Direction { Right, UpRight, Up, UpLeft, Left, DownLeft, Down, DownRight }

/// <summary>Los 4 bordes contra los que puede arañar.</summary>
public enum Wall { Up, Down, Left, Right }

/// <summary>Esquina de la pantalla donde se va a dormir en el horario de sueño.</summary>
public enum Corner { BottomRight, BottomLeft, TopRight, TopLeft }

/// <summary>Qué hace la mascota cuando no está en pausa ni durmiendo por horario.</summary>
public enum Behavior
{
    /// <summary>Alterna sola entre seguir el cursor y merodear por la pantalla.</summary>
    Natural,
    /// <summary>Siempre persigue el cursor, como EkoNeko.</summary>
    Follow,
    /// <summary>Pasea por la pantalla sin hacer caso al cursor.</summary>
    Wander,
}
