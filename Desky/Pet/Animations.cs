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
    const double RunFrame = 0.09;   // en los ratos locos y jugando, las patas van más rápido
    const double ScratchFrame = 0.20;
    const double IdleTick = 0.65;   // ritmo del sueño por horario

    public static readonly Animation Alert = new(0, F("Eko_alert", 1));

    /// <summary>
    /// Reposo al alcanzar el cursor (o al pararse a descansar), distinto cada vez: se sienta,
    /// hace unas cuantas cosas al azar con pausas de duración variable (lamerse, rascarse,
    /// bostezar, quedarse mirando), y cuando le entra el sueño bosteza y se duerme.
    /// Al llegar al final repite solo los dos fotogramas de dormir.
    /// </summary>
    /// <param name="cursorSide">
    /// Hacia dónde tiene el cursor, si está pegado a él: entonces a veces lo araña (con los mismos
    /// gestos que cuando araña el borde de la pantalla).
    /// </param>
    /// <param name="scratchFirst">Lo araña nada más llegar, tras un instante quieto.</param>
    public static Animation RandomIdle(Random rng, Wall? cursorSide = null, bool scratchFirst = false)
    {
        var frames = new List<AnimFrame>();
        double Between(double min, double max) => min + rng.NextDouble() * (max - min);
        void Sit(double min, double max) => frames.Add(F("Eko_stand", Between(min, max)));
        void ScratchCursor(Wall side)
        {
            var (paw1, paw2) = (scratch[side].Frames[0].Sprite, scratch[side].Frames[1].Sprite);
            for (int n = rng.Next(4, 10); n > 0; n--)
            {
                frames.Add(F(paw1, Between(0.14, 0.24)));
                frames.Add(F(paw2, Between(0.14, 0.24)));
            }
        }

        IdleAction last = IdleAction.Stare;
        if (scratchFirst && cursorSide is Wall first)
        {
            Sit(0.3, 0.8);   // llega, se fija en el cursor… y zarpazos
            ScratchCursor(first);
            last = IdleAction.ScratchCursor;
        }
        Sit(0.8, 2.5);   // se queda un momento quieto

        int actions = rng.Next(2, 6);
        for (int i = 0; i < actions; i++)
        {
            var action = PickIdleAction(rng, last, canScratchCursor: cursorSide is not null);
            last = action;
            switch (action)
            {
                case IdleAction.ScratchCursor:
                    ScratchCursor(cursorSide!.Value);
                    break;
                case IdleAction.Lick:
                    for (int n = rng.Next(2, 5); n > 0; n--)
                    {
                        frames.Add(F("Eko_lame", Between(0.35, 0.75)));
                        frames.Add(F("Eko_stand", Between(0.2, 0.6)));
                    }
                    break;
                case IdleAction.Scratch:
                    for (int n = rng.Next(3, 8); n > 0; n--)
                    {
                        frames.Add(F("Eko_rasca", Between(0.15, 0.3)));
                        frames.Add(F("Eko_rasca2", Between(0.15, 0.3)));
                    }
                    frames.Add(F("Eko_rasca", Between(0.2, 0.5)));
                    break;
                case IdleAction.Yawn:
                    frames.Add(F("Eko_bostezo", Between(0.7, 1.4)));
                    break;
                case IdleAction.Stare:
                    Sit(2, 5);   // simplemente se queda mirando
                    break;
            }
            Sit(0.6, 3);
        }

        // Le entra el sueño.
        frames.Add(F("Eko_bostezo", Between(0.9, 1.6)));
        Sit(0.5, 1.5);
        int sleepFrom = frames.Count;
        double breath = Between(0.8, 1.25);   // ritmo de la respiración dormido
        frames.Add(F("Neko_dormido1", breath));
        frames.Add(F("Neko_dormido2", breath * Between(0.9, 1.1)));
        return new Animation(sleepFrom, [.. frames]);
    }

    enum IdleAction { Lick, Scratch, Yawn, Stare, ScratchCursor }

    /// <summary>Elige qué hacer, sin repetir lo mismo dos veces seguidas.</summary>
    static IdleAction PickIdleAction(Random rng, IdleAction last, bool canScratchCursor)
    {
        (IdleAction Action, int Weight)[] options =
            [(IdleAction.Lick, 3), (IdleAction.Scratch, 3), (IdleAction.Yawn, 1), (IdleAction.Stare, 2),
             (IdleAction.ScratchCursor, canScratchCursor ? 1 : 0)];
        var allowed = options.Where(o => o.Action != last && o.Weight > 0).ToArray();
        int roll = rng.Next(allowed.Sum(o => o.Weight));
        foreach (var (action, weight) in allowed)
            if ((roll -= weight) < 0) return action;
        return allowed[^1].Action;
    }

    /// <summary>Los sprites que puede usar el reposo.</summary>
    static readonly string[] IdleSprites =
        ["Eko_stand", "Eko_lame", "Eko_rasca", "Eko_rasca2", "Eko_bostezo", "Neko_dormido1", "Neko_dormido2"];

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

    static readonly Dictionary<Direction, Animation> run =
        walk.ToDictionary(kv => kv.Key, kv => new Animation(0,
            F(kv.Value.Frames[0].Sprite, RunFrame), F(kv.Value.Frames[1].Sprite, RunFrame)));

    static readonly Dictionary<Wall, Animation> scratch = new()
    {
        [Wall.Up] = TwoFrames("RascaSup", ScratchFrame),
        [Wall.Down] = TwoFrames("RascaInf", ScratchFrame),
        [Wall.Left] = TwoFrames("RascaIsq", ScratchFrame),
        [Wall.Right] = TwoFrames("RascaDer", ScratchFrame),
    };

    public static Animation Walk(Direction d) => walk[d];
    public static Animation Run(Direction d) => run[d];
    public static Animation Scratch(Wall w) => scratch[w];

    /// <summary>Todos los sprites que usan las animaciones (para precargarlos).</summary>
    public static IEnumerable<string> AllSprites =>
        new[] { Alert, Sleep, Dragged }.Concat(walk.Values).Concat(scratch.Values)
            .SelectMany(a => a.Frames).Select(f => f.Sprite).Concat(IdleSprites).Distinct();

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
