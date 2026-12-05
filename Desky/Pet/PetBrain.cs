namespace Desky.Pet;

public enum PetState
{
    /// <summary>Quieto: hace la animación de reposo y termina durmiéndose.</summary>
    Resting,
    /// <summary>Se acaba de despertar; en un momento empieza a perseguir.</summary>
    Alert,
    /// <summary>Camina hacia el cursor.</summary>
    Chasing,
    /// <summary>El cursor está fuera de su alcance (p. ej. sobre la barra de tareas): araña el borde.</summary>
    WallScratch,
}

/// <summary>
/// Comportamiento de la mascota, sin nada de WPF: recibe el tiempo, el cursor y el área
/// de trabajo, y decide la posición y el sprite. Todo en píxeles físicos de pantalla.
/// </summary>
public sealed class PetBrain
{
    // Las distancias van en "cuerpos" (múltiplos del tamaño de la mascota),
    // así el comportamiento es el mismo a cualquier escala.
    public double SpeedBodiesPerSecond { get; set; } = 2.5;
    const double ArriveBodies = 0.05;     // a esta distancia del objetivo, ya llegó
    const double WakeBodies = 0.5;        // cuánto debe moverse el cursor para despertarla
    const double CursorGapBodies = 0.125; // se sienta abajo a la derecha del cursor, sin taparlo (como EkoNeko)
    const double AlertSeconds = 0.5;
    const double WallScratchSeconds = 4.0;

    readonly AnimationPlayer player = new();
    Vec restCursor;      // dónde estaba el cursor cuando se quedó quieta
    double stateTimer;

    /// <summary>Esquina superior izquierda de la mascota.</summary>
    public Vec Position { get; private set; }

    /// <summary>Lado del sprite en píxeles físicos.</summary>
    public double Size { get; set; } = 64;

    public PetState State { get; private set; } = PetState.Resting;

    /// <summary>En pausa no persigue el cursor (como al hacer clic en EkoNeko).</summary>
    public bool Paused { get; private set; }

    public string Sprite => player.Sprite;

    public void Reset(Vec position, Vec cursor, Area area)
    {
        Position = Clamp(position, area);
        State = PetState.Resting;
        restCursor = cursor;
        player.Play(Animations.Idle);
    }

    public void TogglePause(Vec cursor) => SetPaused(!Paused, cursor);

    public void SetPaused(bool paused, Vec cursor)
    {
        if (paused == Paused) return;
        Paused = paused;
        if (Paused) EnterRest(cursor);
        else EnterAlert();
    }

    public void Update(double dt, Vec cursor, Area area)
    {
        // Si cambió el tamaño de la mascota o la barra de tareas, no dejar que quede fuera.
        Position = Clamp(Position, area);

        switch (State)
        {
            case PetState.Resting:
                if (!Paused && ShouldWake(cursor)) EnterAlert();
                break;

            case PetState.Alert:
                stateTimer -= dt;
                if (stateTimer <= 0) State = PetState.Chasing;
                break;

            case PetState.Chasing:
                Chase(dt, cursor, area);
                break;

            case PetState.WallScratch:
                stateTimer -= dt;
                Vec goal = Clamp(TargetFor(cursor), area);
                if ((goal - Position).Length > WakeBodies * Size) State = PetState.Chasing;
                else if (stateTimer <= 0) EnterRest(cursor);
                break;
        }

        player.Update(dt);
    }

    void Chase(double dt, Vec cursor, Area area)
    {
        Vec target = TargetFor(cursor);
        Vec goal = Clamp(target, area);
        Vec delta = goal - Position;
        double distance = delta.Length;
        double step = SpeedBodiesPerSecond * Size * dt;

        if (distance <= Math.Max(step, ArriveBodies * Size))
        {
            Position = goal;
            bool cursorOutOfReach = (target - goal).Length > WakeBodies * Size;
            if (cursorOutOfReach) EnterWallScratch(WallTowards(target, area));
            else EnterRest(cursor);
            return;
        }

        Position += delta * (step / distance);
        player.Play(Animations.Walk(DirectionOf(delta)), keepPhase: true);
    }

    bool ShouldWake(Vec cursor)
    {
        var body = new Area(Position.X, Position.Y, Position.X + Size, Position.Y + Size);
        if (body.Contains(cursor)) return false;   // permite acercar el cursor para hacerle clic
        return (cursor - restCursor).Length > WakeBodies * Size;
    }

    void EnterRest(Vec cursor)
    {
        restCursor = cursor;
        if (State == PetState.Resting) return;     // ya estaba en reposo: no reiniciar la animación
        State = PetState.Resting;
        player.Play(Animations.Idle);
    }

    void EnterAlert()
    {
        State = PetState.Alert;
        stateTimer = AlertSeconds;
        player.Play(Animations.Alert);
    }

    void EnterWallScratch(Wall wall)
    {
        State = PetState.WallScratch;
        stateTimer = WallScratchSeconds;
        player.Play(Animations.Scratch(wall));
    }

    /// <summary>
    /// Posición (esquina superior izquierda) junto al cursor. El cursor queda fuera del sprite,
    /// así un clic en otra ventana nunca cae sobre la mascota por accidente.
    /// </summary>
    Vec TargetFor(Vec cursor) =>
        new(cursor.X + CursorGapBodies * Size, cursor.Y + CursorGapBodies * Size);

    Vec Clamp(Vec p, Area area) => new(
        Math.Clamp(p.X, area.Left, Math.Max(area.Left, area.Right - Size)),
        Math.Clamp(p.Y, area.Top, Math.Max(area.Top, area.Bottom - Size)));

    /// <summary>El borde que más se interpone entre la mascota y el objetivo.</summary>
    Wall WallTowards(Vec target, Area area)
    {
        (Wall wall, double overshoot)[] sides =
        [
            (Wall.Right, target.X - (area.Right - Size)),
            (Wall.Left, area.Left - target.X),
            (Wall.Down, target.Y - (area.Bottom - Size)),
            (Wall.Up, area.Top - target.Y),
        ];
        return sides.MaxBy(s => s.overshoot).wall;
    }

    /// <summary>Convierte un vector de pantalla (Y hacia abajo) en una de las 8 direcciones.</summary>
    public static Direction DirectionOf(Vec delta)
    {
        double angle = Math.Atan2(-delta.Y, delta.X);           // -Y: en pantalla, arriba es negativo
        int sector = (int)Math.Round(angle / (Math.PI / 4));    // -4..4, sectores de 45°
        return (Direction)(((sector % 8) + 8) % 8);
    }
}
