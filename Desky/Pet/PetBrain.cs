namespace Desky.Pet;

public enum PetState
{
    /// <summary>Quieta: hace la animación de reposo y termina durmiéndose.</summary>
    Resting,
    /// <summary>Se acaba de despertar; en un momento empieza a perseguir.</summary>
    Alert,
    /// <summary>Camina hacia el cursor.</summary>
    Chasing,
    /// <summary>El cursor está fuera de su alcance (p. ej. sobre la barra de tareas): araña el borde.</summary>
    WallScratch,
    /// <summary>Pasea hacia un sitio al azar.</summary>
    Wandering,
    /// <summary>La estás arrastrando con el ratón.</summary>
    Dragged,
    /// <summary>Horario de sueño: camina hacia su esquina.</summary>
    GoingToBed,
    /// <summary>Horario de sueño: duerme en su esquina.</summary>
    Sleeping,
}

/// <summary>En el comportamiento natural, qué le apetece ahora.</summary>
public enum Mood { Follow, Wander }

/// <summary>
/// Comportamiento de la mascota, sin nada de WPF: recibe el tiempo, el cursor y los monitores,
/// y decide la posición, el sprite y lo que dice. Todo en píxeles físicos de pantalla.
/// </summary>
public sealed class PetBrain
{
    // ---- Ajustes que cambia la app ----

    public double SpeedBodiesPerSecond { get; set; } = 2.5;
    public Behavior Behavior { get; set; } = Behavior.Natural;
    public Corner BedCorner { get; set; } = Corner.BottomRight;

    /// <summary>
    /// Número de la mascota (0, 1, 2…). Con varias mascotas, cada una se sienta en un lado
    /// distinto del cursor y en un hueco distinto de la esquina de dormir.
    /// </summary>
    public int Slot { get; set; }

    double size = 64;

    /// <summary>
    /// Lado del sprite en píxeles físicos. Cambia al pasar a un monitor con otro escalado;
    /// la mascota crece o encoge alrededor de su centro para no "saltar" de vuelta al otro monitor.
    /// </summary>
    public double Size
    {
        get => size;
        set
        {
            if (value <= 0 || value == size) return;
            if (State == PetState.Dragged) grabOffset *= value / size;   // sigue agarrada por el mismo punto
            else Position += new Vec((size - value) / 2, (size - value) / 2);
            size = value;
        }
    }

    // ---- Constantes: las distancias van en "cuerpos" (múltiplos de Size) ----

    const double ArriveBodies = 0.05;          // a esta distancia del objetivo, ya llegó
    const double WakeBodies = 0.5;             // cuánto debe moverse el cursor para despertarla
    const double CursorGapBodies = 0.125;      // hueco entre el cursor y la mascota
    const double WanderSpeedFactor = 0.6;      // pasea más despacio de lo que persigue
    const double AlertSeconds = 0.5;
    const double WallScratchSeconds = 4.0;
    const double DropCalmSeconds = 3.0;        // tras soltarla, no persigue enseguida
    const double CaughtAfterSeconds = 3.0;     // solo celebra si la persecución fue larga
    const double CuriousCursorSpeed = 8;       // cuerpos/s: un cursor rápido cerca le llama la atención
    const double WakeFromSleepChance = 0.5;     // al alejar el cursor estando dormido, probabilidad de despertarse
    const double SleepOnMinSeconds = 3, SleepOnMaxSeconds = 6;   // si sigue durmiendo, tiempo sin volver a intentarlo
    const double CuriousRadiusBodies = 2;     // desde su centro: solo si el cursor pasa cerca

    static readonly Vec[] SlotSides = [new(1, 1), new(-1, 1), new(1, -1), new(-1, -1)];

    readonly Random rng;
    readonly AnimationPlayer player = new();
    string? speech;

    Vec restCursor, lastCursor, wanderTarget, grabOffset, scratchGoal;
    bool hasLastCursor;
    double stateTimer, restTimer, calmTimer, moodTimer, chatterTimer, chaseTime;

    public PetBrain(int? seed = null)
    {
        rng = seed is int s ? new Random(s) : new Random();
        moodTimer = Between(15, 45);
        chatterTimer = Between(20, 60);
    }

    // ---- Estado visible ----

    /// <summary>Esquina superior izquierda de la mascota.</summary>
    public Vec Position { get; private set; }
    public PetState State { get; private set; } = PetState.Resting;
    public Mood Mood { get; private set; } = Mood.Follow;

    /// <summary>En pausa se queda quieta (como al hacer clic en EkoNeko).</summary>
    public bool Paused { get; private set; }

    public string Sprite => player.Sprite;
    public bool IsAsleep => Sprite.StartsWith("Neko_dormido", StringComparison.Ordinal);

    /// <summary>Lo que quiere decir en un bocadillo (o null). Al leerlo se borra.</summary>
    public string? TakeSpeech()
    {
        var s = speech;
        speech = null;
        return s;
    }

    Vec Center => Position + Half;
    Vec Half => new(Size / 2, Size / 2);

    bool FollowsCursor => Behavior == Behavior.Follow || (Behavior == Behavior.Natural && Mood == Mood.Follow);

    // ---- Órdenes desde fuera ----

    public void Reset(Vec position, Vec cursor, ScreenLayout screens)
    {
        Position = screens.WorkAreaAt(position + Half).ClampSquare(position, Size);
        State = PetState.Resting;
        restCursor = cursor;
        restTimer = Between(3, 8);
        player.Play(Animations.RandomIdle(rng));
    }

    public void SetPaused(bool paused, Vec cursor)
    {
        if (paused == Paused) return;
        Paused = paused;
        if (Paused || !FollowsCursor)
        {
            EnterRest(cursor);
            restTimer = Between(1, 3);
        }
        else
        {
            EnterAlert();
        }
    }

    /// <summary>Un clic sobre la mascota: pausa o reanuda (salvo si duerme por horario).</summary>
    public void Poke(Vec cursor)
    {
        if (State is PetState.Sleeping or PetState.GoingToBed)
        {
            Say(Speech.LeaveMeAlone);
            return;
        }
        SetPaused(!Paused, cursor);
        Say(Paused ? Speech.Paused : Speech.Resumed);
    }

    /// <summary>Saluda (al aparecer una mascota nueva).</summary>
    public void Greet() => Say(Speech.Hello);

    public void BeginDrag(Vec cursor)
    {
        grabOffset = cursor - Position;
        State = PetState.Dragged;
        player.Play(Animations.Dragged);
        if (rng.NextDouble() < 0.6) Say(Speech.Dragged);
    }

    public void EndDrag(Vec cursor, ScreenLayout screens)
    {
        if (State != PetState.Dragged) return;
        Position = screens.WorkAreaAt(Center).ClampSquare(Position, Size);
        EnterRest(cursor);
        calmTimer = DropCalmSeconds;
    }

    // ---- Cada fotograma ----

    public void Update(double dt, Vec cursor, ScreenLayout screens, bool bedtime = false)
    {
        double cursorSpeed = hasLastCursor && dt > 0 ? (cursor - lastCursor).Length / dt : 0;
        lastCursor = cursor;
        hasLastCursor = true;

        if (State == PetState.Dragged)
        {
            Vec p = cursor - grabOffset;
            Position = screens.DisplayAt(p + Half).Bounds.ClampSquare(p, Size);
            player.Update(dt);
            return;
        }

        // Horario de sueño: se va a su esquina; al terminar, se despierta.
        bool inBed = State is PetState.GoingToBed or PetState.Sleeping;
        if (bedtime && !Paused && !inBed)
        {
            State = PetState.GoingToBed;
            Say(Speech.GoodNight);
        }
        else if (!bedtime && inBed)
        {
            EnterRest(cursor);
            Say(Speech.GoodMorning);
        }

        // Si cambió su tamaño o la barra de tareas, que no quede fuera (salvo mientras camina
        // de un monitor a otro, que puede asomar por el borde).
        if (State is not (PetState.Chasing or PetState.Wandering or PetState.GoingToBed))
            Position = screens.WorkAreaAt(Center).ClampSquare(Position, Size);

        if (!bedtime && !Paused) UpdateMood(dt, cursor, cursorSpeed);
        UpdateChatter(dt);
        calmTimer -= dt;

        switch (State)
        {
            case PetState.Resting:
                if (Paused) break;
                if (FollowsCursor)
                {
                    if (calmTimer <= 0 && ShouldWake(cursor))
                    {
                        if (!IsAsleep || rng.NextDouble() < WakeFromSleepChance) EnterAlert();
                        else KeepSleeping(cursor);
                    }
                }
                else if ((restTimer -= dt) <= 0)
                {
                    StartWander(screens);
                }
                break;

            case PetState.Alert:
                if ((stateTimer -= dt) <= 0)
                {
                    State = PetState.Chasing;
                    chaseTime = 0;
                }
                break;

            case PetState.Chasing:
                if (FollowsCursor) Chase(dt, cursor, screens);
                else RestAWhile(cursor, 1, 4);
                break;

            case PetState.WallScratch:
                if (!FollowsCursor)
                {
                    RestAWhile(cursor, 1, 4);
                    break;
                }
                Vec goal = GoalFor(cursor, screens, out _, out _);
                if ((goal - scratchGoal).Length > WakeBodies * Size) State = PetState.Chasing;
                else if ((stateTimer -= dt) <= 0) EnterRest(cursor);
                break;

            case PetState.Wandering:
                if (FollowsCursor)
                {
                    EnterAlert();
                    break;
                }
                if (MoveTowards(wanderTarget, SpeedBodiesPerSecond * WanderSpeedFactor, dt, screens) != MoveResult.Moved)
                    RestAWhile(cursor, 4, 20);
                break;

            case PetState.GoingToBed:
                if (MoveTowards(BedSpot(screens), SpeedBodiesPerSecond, dt, screens) != MoveResult.Moved)
                {
                    State = PetState.Sleeping;
                    player.Play(Animations.Sleep);
                }
                break;

            case PetState.Sleeping:
                break;
        }

        player.Update(dt);
    }

    // ---- Humor (comportamiento natural) ----

    void UpdateMood(double dt, Vec cursor, double cursorSpeed)
    {
        if (Behavior != Behavior.Natural) return;

        if (Mood == Mood.Follow)
        {
            // Mientras juegas con ella no se aburre: el tiempo solo corre cuando está quieta
            // (y más despacio si está dormida).
            if (State == PetState.Resting) moodTimer -= IsAsleep ? dt / 2 : dt;
            if (moodTimer <= 0)
            {
                Mood = Mood.Wander;
                moodTimer = Between(20, 60);
                restTimer = Between(0, 5);
            }
        }
        else
        {
            moodTimer -= dt;
            bool curious = cursorSpeed > CuriousCursorSpeed * Size
                           && (cursor - Center).Length < CuriousRadiusBodies * Size;
            if (curious || moodTimer <= 0)
            {
                Mood = Mood.Follow;
                moodTimer = Between(15, 45);
                if (curious) Say(Speech.Curious);
            }
        }
    }

    void UpdateChatter(double dt)
    {
        if ((chatterTimer -= dt) > 0) return;
        chatterTimer = Between(25, 70);
        if (IsAsleep) Say(Speech.Sleepy);
        else if (State is PetState.Resting or PetState.Wandering) Say(Speech.Chatter);
    }

    // ---- Movimiento ----

    enum MoveResult { Moved, Arrived, Blocked }

    void Chase(double dt, Vec cursor, ScreenLayout screens)
    {
        chaseTime += dt;
        Vec goal = GoalFor(cursor, screens, out Vec target, out Area area);
        switch (MoveTowards(goal, SpeedBodiesPerSecond, dt, screens))
        {
            case MoveResult.Arrived when (target - goal).Length > WakeBodies * Size:
                EnterWallScratch(WallTowards(target, area), goal);
                break;
            case MoveResult.Arrived:
                if (chaseTime > CaughtAfterSeconds && rng.NextDouble() < 0.5) Say(Speech.Caught);
                EnterRest(cursor);
                break;
            case MoveResult.Blocked:
                EnterWallScratch(WallFacing(goal - Position), goal);
                break;
        }
    }

    /// <summary>
    /// Da un paso hacia <paramref name="goal"/>. El centro de la mascota debe quedar siempre
    /// en el área de trabajo de algún monitor; si el paso directo se sale (un hueco entre
    /// monitores), intenta avanzar solo en horizontal o solo en vertical.
    /// </summary>
    MoveResult MoveTowards(Vec goal, double speed, double dt, ScreenLayout screens)
    {
        Vec delta = goal - Position;
        double distance = delta.Length;
        double step = speed * Size * dt;

        if (distance <= Math.Max(step, ArriveBodies * Size))
        {
            Position = goal;
            return MoveResult.Arrived;
        }

        Vec[] moves =
        [
            delta * (step / distance),
            new(Math.Sign(delta.X) * Math.Min(step, Math.Abs(delta.X)), 0),
            new(0, Math.Sign(delta.Y) * Math.Min(step, Math.Abs(delta.Y))),
        ];
        foreach (var move in moves)
        {
            if (move.Length < 1e-9) continue;
            Vec next = Position + move;
            if (!screens.InWorkArea(next + Half)) continue;
            Position = next;
            player.Play(Animations.Walk(DirectionOf(move)), keepPhase: true);
            return MoveResult.Moved;
        }
        return MoveResult.Blocked;
    }

    /// <summary>Dónde quiere sentarse respecto al cursor, ya metido en el monitor del cursor.</summary>
    Vec GoalFor(Vec cursor, ScreenLayout screens, out Vec target, out Area area)
    {
        target = TargetFor(cursor);
        area = screens.WorkAreaAt(cursor);
        return area.ClampSquare(target, Size);
    }

    /// <summary>
    /// Esquina superior izquierda junto al cursor, sin taparlo. La mascota 0 se sienta abajo
    /// a la derecha (como EkoNeko), la 1 abajo a la izquierda, la 2 arriba a la derecha…
    /// </summary>
    Vec TargetFor(Vec cursor)
    {
        Vec side = SlotSides[Slot % SlotSides.Length];
        double gap = CursorGapBodies + Slot / SlotSides.Length * 1.1;
        double x = side.X > 0 ? cursor.X + gap * Size : cursor.X - (gap + 1) * Size;
        double y = side.Y > 0 ? cursor.Y + gap * Size : cursor.Y - (gap + 1) * Size;
        return new Vec(x, y);
    }

    Vec BedSpot(ScreenLayout screens)
    {
        Area area = screens.WorkAreaAt(Center);
        double offset = Slot * Size;  // varias mascotas duermen en fila
        double x = BedCorner is Corner.BottomLeft or Corner.TopLeft ? area.Left + offset : area.Right - Size - offset;
        double y = BedCorner is Corner.TopLeft or Corner.TopRight ? area.Top : area.Bottom - Size;
        return area.ClampSquare(new Vec(x, y), Size);
    }

    void StartWander(ScreenLayout screens)
    {
        // Busca un sitio que no esté demasiado cerca, para que el paseo se note.
        for (int i = 0; i < 5; i++)
        {
            Vec spot = screens.RandomSpot(Center, Size, rng);
            wanderTarget = screens.WorkAreaAt(spot + Half).ClampSquare(spot, Size);
            if ((wanderTarget - Position).Length > 2 * Size) break;
        }
        State = PetState.Wandering;
    }

    bool ShouldWake(Vec cursor)
    {
        var body = new Area(Position.X, Position.Y, Position.X + Size, Position.Y + Size);
        if (body.Contains(cursor)) return false;   // permite acercar el cursor para hacerle clic
        return (cursor - restCursor).Length > WakeBodies * Size;
    }

    // ---- Cambios de estado ----

    void EnterRest(Vec cursor)
    {
        restCursor = cursor;
        if (State == PetState.Resting) return;     // ya estaba en reposo: no reiniciar la animación
        State = PetState.Resting;
        restTimer = Between(3, 10);
        player.Play(Animations.RandomIdle(rng));
    }

    /// <summary>
    /// Dormido, ha notado que el cursor se alejó pero decide no levantarse. Toma esa posición
    /// del cursor como nueva referencia: solo volverá a pensárselo si el cursor se mueve otra vez
    /// después de un rato.
    /// </summary>
    void KeepSleeping(Vec cursor)
    {
        restCursor = cursor;
        calmTimer = Between(SleepOnMinSeconds, SleepOnMaxSeconds);
        if (rng.NextDouble() < 0.4) Say(Speech.Sleepy);
    }

    void RestAWhile(Vec cursor, double min, double max)
    {
        EnterRest(cursor);
        restTimer = Between(min, max);
    }

    void EnterAlert()
    {
        State = PetState.Alert;
        stateTimer = AlertSeconds;
        player.Play(Animations.Alert);
    }

    void EnterWallScratch(Wall wall, Vec goal)
    {
        State = PetState.WallScratch;
        stateTimer = WallScratchSeconds;
        scratchGoal = goal;
        player.Play(Animations.Scratch(wall));
    }

    void Say(string[] options) => speech = Speech.Pick(options, rng);

    double Between(double min, double max) => min + rng.NextDouble() * (max - min);

    // ---- Utilidades ----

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

    static Wall WallFacing(Vec direction) =>
        Math.Abs(direction.X) >= Math.Abs(direction.Y)
            ? (direction.X >= 0 ? Wall.Right : Wall.Left)
            : (direction.Y >= 0 ? Wall.Down : Wall.Up);

    /// <summary>Convierte un vector de pantalla (Y hacia abajo) en una de las 8 direcciones.</summary>
    public static Direction DirectionOf(Vec delta)
    {
        double angle = Math.Atan2(-delta.Y, delta.X);           // -Y: en pantalla, arriba es negativo
        int sector = (int)Math.Round(angle / (Math.PI / 4));    // -4..4, sectores de 45°
        return (Direction)(((sector % 8) + 8) % 8);
    }
}
