namespace Desky.Pet;

/// <summary>Un fotograma: qué sprite mostrar y durante cuántos segundos.</summary>
public sealed record AnimFrame(string Sprite, double Seconds);

/// <summary>
/// Una secuencia de fotogramas. Al terminar vuelve al fotograma <see cref="LoopFrom"/>,
/// así una animación puede tener una "introducción" y luego repetir solo el final.
/// </summary>
public sealed class Animation(int loopFrom, params AnimFrame[] frames)
{
    public IReadOnlyList<AnimFrame> Frames { get; } = frames;
    public int LoopFrom { get; } = loopFrom;
}

/// <summary>Tabla con todas las animaciones de la mascota. Para ajustar tiempos, edita aquí.</summary>
public static class Animations
{
    const double WalkFrame = 0.20;
    const double ScratchFrame = 0.20;
    const double IdleTick = 0.65;   // igual que el temporizador de reposo de EkoNeko

    public static readonly Animation Alert = new(0, F("Eko_alert", 1));

    /// <summary>
    /// Reposo, igual que EkoNeko: quieto, se lame, se rasca, bosteza y se duerme.
    /// Al llegar al final repite solo los dos fotogramas de dormir.
    /// </summary>
    public static readonly Animation Idle = new(loopFrom: 13,
        F("Eko_stand", IdleTick * 4),
        F("Eko_lame", IdleTick), F("Eko_stand", IdleTick),
        F("Eko_lame", IdleTick), F("Eko_stand", IdleTick),
        F("Eko_rasca", IdleTick), F("Eko_rasca2", IdleTick),
        F("Eko_rasca", IdleTick), F("Eko_rasca2", IdleTick),
        F("Eko_rasca", IdleTick),
        F("Eko_stand", IdleTick), F("Eko_bostezo", IdleTick), F("Eko_stand", IdleTick),
        F("Neko_dormido1", IdleTick), F("Neko_dormido2", IdleTick));

    /// <summary>Horario de sueño: bosteza y se duerme enseguida.</summary>
    public static readonly Animation Sleep = new(loopFrom: 2,
        F("Eko_bostezo", IdleTick), F("Eko_stand", IdleTick),
        F("Neko_dormido1", IdleTick * 1.5), F("Neko_dormido2", IdleTick * 1.5));

    /// <summary>Mientras la arrastras con el ratón.</summary>
    public static readonly Animation Dragged = new(0, F("Eko_alert", 1));

    static readonly Dictionary<Direction, Animation> walk = new()
    {
        [Direction.Right] = TwoFrames("MovDer", WalkFrame),
        [Direction.UpRight] = TwoFrames("MovSupDer", WalkFrame),
        [Direction.Up] = TwoFrames("MovSup", WalkFrame),
        [Direction.UpLeft] = TwoFrames("MovSupIsq", WalkFrame),
        [Direction.Left] = TwoFrames("MovIsq", WalkFrame),
        [Direction.DownLeft] = TwoFrames("MovInfIsq", WalkFrame),
        [Direction.Down] = TwoFrames("MovInf", WalkFrame),
        [Direction.DownRight] = TwoFrames("MovInfDer", WalkFrame),
    };

    static readonly Dictionary<Wall, Animation> scratch = new()
    {
        [Wall.Up] = TwoFrames("RascaSup", ScratchFrame),
        [Wall.Down] = TwoFrames("RascaInf", ScratchFrame),
        [Wall.Left] = TwoFrames("RascaIsq", ScratchFrame),
        [Wall.Right] = TwoFrames("RascaDer", ScratchFrame),
    };

    public static Animation Walk(Direction d) => walk[d];
    public static Animation Scratch(Wall w) => scratch[w];

    /// <summary>Todos los sprites que usan las animaciones (para precargarlos).</summary>
    public static IEnumerable<string> AllSprites =>
        new[] { Alert, Idle, Sleep, Dragged }.Concat(walk.Values).Concat(scratch.Values)
            .SelectMany(a => a.Frames).Select(f => f.Sprite).Distinct();

    static AnimFrame F(string sprite, double seconds) => new(sprite, seconds);
    static Animation TwoFrames(string prefix, double seconds) =>
        new(0, F(prefix + "1", seconds), F(prefix + "2", seconds));
}

/// <summary>Reproduce una <see cref="Animation"/> avanzando con el tiempo transcurrido.</summary>
public sealed class AnimationPlayer
{
    Animation? current;
    int index;
    double elapsed;

    public Animation? Current => current;
    public string Sprite => current?.Frames[index].Sprite ?? "Eko_stand";

    /// <param name="keepPhase">
    /// Conserva el fotograma actual al cambiar de animación (al girar mientras camina,
    /// para que el paso no se reinicie).
    /// </param>
    public void Play(Animation animation, bool keepPhase = false)
    {
        if (ReferenceEquals(animation, current)) return;
        if (!keepPhase || index >= animation.Frames.Count)
        {
            index = 0;
            elapsed = 0;
        }
        current = animation;
    }

    public void Update(double dt)
    {
        if (current is null) return;
        elapsed += dt;
        while (elapsed >= current.Frames[index].Seconds)
        {
            elapsed -= current.Frames[index].Seconds;
            index = index + 1 < current.Frames.Count ? index + 1 : current.LoopFrom;
        }
    }
}
