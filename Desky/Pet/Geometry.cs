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
    public bool Contains(Vec p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;
}

/// <summary>Las 8 direcciones en las que puede caminar la mascota.</summary>
public enum Direction { Right, UpRight, Up, UpLeft, Left, DownLeft, Down, DownRight }

/// <summary>Los 4 bordes contra los que puede arañar.</summary>
public enum Wall { Up, Down, Left, Right }
