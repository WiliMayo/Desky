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
    /// <summary>Llevas un rato sin tocar el ordenador: se duerme donde está y te saluda al volver.</summary>
    Napping,
    /// <summary>Rato loco: corre a toda velocidad de un sitio a otro.</summary>
    Zoomies,
    /// <summary>Jugando con otro gato: lo persigue.</summary>
    PlayChase,
    /// <summary>Jugando con otro gato: huye de él.</summary>
    PlayFlee,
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

    /// <summary>
    /// Cuánto más rápida o más lenta es esta mascota que la velocidad elegida (1 = igual).
    /// Así, con varios gatos, no se mueven todos a la vez como soldados.
    /// </summary>
    public double SpeedVariation { get; set; } = 1;

    /// <summary>Elige al azar una variación para un gato adicional: entre un 3 % y un 12 % más rápido o más lento.</summary>
    public static double RandomSpeedVariation(Random rng) =>
        1 + (rng.Next(2) == 0 ? -1 : 1) * (0.03 + rng.NextDouble() * 0.09);
    public Behavior Behavior { get; set; } = Behavior.Natural;
    public Corner BedCorner { get; set; } = Corner.BottomRight;

    /// <summary>
    /// Número de la mascota (0, 1, 2…): su hueco en la fila de la esquina de dormir y, si dos
    /// gatos que te siguen quieren el mismo sitio junto al cursor, quién lo cede (el de número mayor).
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
    const double ChatterMinSeconds = 65, ChatterMaxSeconds = 180;   // despierto, un maullido espontáneo cada 65–180 s
    const double PurrMinSeconds = 150, PurrMaxSeconds = 360;   // dormido, un ronroneo cada 2,5–6 minutos
    const double RallyChance = 0.03;           // al ponerse a seguirte, a veces arrastra a todos los demás
    const double ScratchCursorBodies = 1.0;    // a esta distancia (en cuadrado, desde su centro) puede arañar el cursor
    const double ScratchCursorOnArrival = 0.4; // probabilidad de arañarlo nada más alcanzarlo (si lo tiene pegado)
    const double DropCalmSeconds = 3.0;        // tras soltarla, no persigue enseguida
    const double CaughtAfterSeconds = 3.0;     // solo celebra si la persecución fue larga
    const double CuriousCursorSpeed = 8;       // cuerpos/s: un cursor rápido cerca le llama la atención
    const double WakeFromSleepChance = 0.5;     // al alejar el cursor estando dormido, probabilidad de despertarse
    const double SleepOnMinSeconds = 3, SleepOnMaxSeconds = 6;   // si sigue durmiendo, tiempo sin volver a intentarlo
    const double CuriousRadiusBodies = 2;     // desde su centro: solo si el cursor pasa cerca
    const double ZoomiesMinSeconds = 180, ZoomiesMaxSeconds = 480;   // tiempo despierto entre ratos locos
    const double ZoomiesSpeedFactor = 2.4;
    const double PlayMinSeconds = 40, PlayMaxSeconds = 120;   // cada cuánto intenta jugar con otro gato
    const double PlayChaseSpeedFactor = 1.6, PlayFleeSpeedFactor = 1.3;
    const double CatchBodies = 0.7;           // distancia a la que "atrapa" al otro gato
    const double GreetBodies = 1.6;           // dos gatos a esta distancia pueden saludarse

    // Sitio junto al cursor: cada gato elige uno al azar que no pise el de otro gato. Distancias
    // "en cuadrado" entre las esquinas de dos gatos (la mayor de la horizontal y la vertical): 1 = se tocan.
    const double SpotApartBodies = 1.0;
    const double CursorSpotSpreadBodies = 0.6;   // cuánto más lejos del cursor puede sentarse (si hay sitio)
    const double CursorAtWallBodies = 0.35;      // el cursor está tan pegado al borde (o fuera) que araña la pared

    readonly Random rng;
    readonly AnimationPlayer player = new();
    string? speech;

    Vec restCursor, lastCursor, wanderTarget, grabOffset, scratchGoal;
    Vec cursorOffset, claimedSpot;            // dónde se sienta respecto al cursor y el sitio que ocupa o va a ocupar
    double spotCheckTimer;
    bool hasLastCursor;
    double stateTimer, restTimer, calmTimer, moodTimer, chatterTimer, chaseTime;
    double curiousCooldown;   // tras decidir no hacer caso a un cursor rápido, un rato sin volver a pensárselo
    bool moodChecked;         // al empezar, con varios gatos, no todos salen siguiendo el cursor
    bool chatterAsleep;   // si chatterTimer cuenta para ronronear (dormido) o para maullar (despierto)

    // Ratos locos, juegos con otros gatos y siesta en tu ausencia.
    double zoomiesTimer, playTimer, greetCooldown, wakeGreetDelay = -1;
    int zoomLegs;
    Vec zoomTarget, fleeTarget;
    bool napWithFriend;
    PetBrain? playmate;
    IReadOnlyList<PetBrain> friends = [];

    public PetBrain(int? seed = null)
    {
        rng = seed is int s ? new Random(s) : new Random();
        moodTimer = Between(15, 45);
        chatterTimer = Between(ChatterMinSeconds / 2, ChatterMaxSeconds / 2);   // el primero, algo antes
        zoomiesTimer = Between(ZoomiesMinSeconds, ZoomiesMaxSeconds);
        playTimer = Between(PlayMinSeconds, PlayMaxSeconds);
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

    /// <summary>Su velocidad real, en cuerpos por segundo.</summary>
    double Speed => SpeedBodiesPerSecond * SpeedVariation;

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
        LeavePlay();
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
        if (State is PetState.Sleeping or PetState.GoingToBed or PetState.Napping)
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
        LeavePlay();
        napWithFriend = false;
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

    /// <param name="bedtime">Es la hora del horario de sueño.</param>
    /// <param name="away">Llevas un rato sin tocar el ratón ni el teclado.</param>
    /// <param name="friends">Las demás mascotas (puede incluir a esta), para jugar y saludarse.</param>
    public void Update(double dt, Vec cursor, ScreenLayout screens, bool bedtime = false, bool away = false,
        IReadOnlyList<PetBrain>? friends = null)
    {
        this.friends = friends ?? [];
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
            LeavePlay();
            State = PetState.GoingToBed;
            Say(Speech.GoodNight);
        }
        else if (!bedtime && inBed)
        {
            EnterRest(cursor);
            Say(Speech.GoodMorning);
        }

        // Te fuiste: se echa una siesta donde está (salvo en pausa o con el horario de sueño).
        if (away && !bedtime && !Paused && State is not (PetState.Napping or PetState.GoingToBed or PetState.Sleeping))
            StartNap();

        // Si cambió su tamaño o la barra de tareas, que no quede fuera (salvo mientras camina
        // de un monitor a otro, que puede asomar por el borde).
        if (State is not (PetState.Chasing or PetState.Wandering or PetState.GoingToBed
                          or PetState.Zoomies or PetState.PlayChase or PetState.PlayFlee))
            Position = screens.WorkAreaAt(Center).ClampSquare(Position, Size);

        if (!bedtime && !Paused) UpdateMood(dt, cursor, cursorSpeed);
        UpdateChatter(dt);
        calmTimer -= dt;
        greetCooldown -= dt;
        if (!bedtime && !away && !Paused) UpdateUrges(dt, screens);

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
                if ((stateTimer -= dt) <= 0) StartChase(cursor, screens);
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
                Vec goal = GoalFor(cursor, screens, out _);
                if ((goal - scratchGoal).Length > WakeBodies * Size) State = PetState.Chasing;
                else if ((stateTimer -= dt) <= 0) EnterRest(cursor);
                break;

            case PetState.Wandering:
                if (FollowsCursor)
                {
                    EnterAlert();
                    break;
                }
                if (MoveTowards(wanderTarget, Speed * WanderSpeedFactor, dt, screens) != MoveResult.Moved)
                {
                    if (napWithFriend) NapNextToFriend(cursor);
                    else
                    {
                        RestAWhile(cursor, 4, 20);
                        TryGreetFriend();
                    }
                }
                break;

            case PetState.GoingToBed:
                if (MoveTowards(BedSpot(screens), Speed, dt, screens) != MoveResult.Moved)
                {
                    State = PetState.Sleeping;
                    player.Play(Animations.Sleep);
                }
                break;

            case PetState.Sleeping:
                break;

            case PetState.Napping:
                if (away)
                {
                    wakeGreetDelay = -1;
                    break;
                }
                // Has vuelto: cada gato se despierta con un pequeño retraso distinto y te saluda.
                if (wakeGreetDelay < 0) wakeGreetDelay = Between(0.2, 1.5);
                else if ((wakeGreetDelay -= dt) <= 0)
                {
                    Say(Speech.WelcomeBack);
                    if (FollowsCursor) EnterAlert();
                    else RestAWhile(cursor, 2, 6);
                }
                break;

            case PetState.Zoomies:
                if (MoveTowards(zoomTarget, Speed * ZoomiesSpeedFactor, dt, screens, running: true) != MoveResult.Moved)
                {
                    if (--zoomLegs > 0) zoomTarget = ZoomSpot(screens);
                    else if (FollowsCursor) StartChase(cursor, screens);   // vuelve contigo
                    else RestAWhile(cursor, 3, 10);
                }
                break;

            case PetState.PlayChase:
                UpdatePlayChase(dt, cursor, screens);
                break;

            case PetState.PlayFlee:
                UpdatePlayFlee(dt, cursor, screens);
                break;
        }

        if (State is not (PetState.Chasing or PetState.WallScratch)) claimedSpot = Position;
        player.Update(dt);
    }

    // ---- Humor (comportamiento natural) ----

    /// <summary>
    /// Con varios gatos, cuantos más te siguen ya, menos ganas tiene este de unirse: con uno
    /// siguiéndote, la mitad; con dos, un tercio… Así no suelen ir todos detrás del cursor a la vez.
    /// </summary>
    bool WantsToJoinFollowers()
    {
        int followers = Others.Count(o => o.FollowsCursor && !o.Paused);
        return rng.NextDouble() < 1.0 / (1 + followers);
    }

    /// <summary>
    /// De vez en cuando, al ponerse a seguirte, llama a los demás y se apuntan todos a la vez
    /// (los que están en modo Natural y no en pausa).
    /// </summary>
    void Rally()
    {
        var joining = Others.Where(o => o.Behavior == Behavior.Natural && !o.Paused && o.Mood == Mood.Wander
                                        && o.State != PetState.Dragged).ToList();
        if (joining.Count == 0) return;
        if (speech is null) Say(Speech.Play);
        foreach (var o in joining)
        {
            o.Mood = Mood.Follow;
            o.moodTimer = o.Between(15, 45);
        }
    }

    void UpdateMood(double dt, Vec cursor, double cursorSpeed)
    {
        if (Behavior != Behavior.Natural) return;

        if (!moodChecked)
        {
            moodChecked = true;
            if (Mood == Mood.Follow && !WantsToJoinFollowers())
            {
                Mood = Mood.Wander;
                moodTimer = Between(10, 40);
            }
        }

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
            curiousCooldown -= dt;
            bool curious = curiousCooldown <= 0 && cursorSpeed > CuriousCursorSpeed * Size
                           && (cursor - Center).Length < CuriousRadiusBodies * Size;
            if (!curious && moodTimer > 0) return;
            if (!WantsToJoinFollowers())
            {
                // Ya te siguen otros: de momento sigue a lo suyo.
                if (curious) curiousCooldown = Between(8, 20);
                else moodTimer = Between(15, 40);
                return;
            }
            Mood = Mood.Follow;
            moodTimer = Between(15, 45);
            if (curious) Say(Speech.Curious);
            if (rng.NextDouble() < RallyChance) Rally();
        }
    }

    /// <summary>
    /// De vez en cuando dice algo: despierto, un maullido; dormido, solo un ronroneo y muy de tarde
    /// en tarde. Al dormirse o despertarse vuelve a empezar la cuenta, para no ronronear nada más dormirse.
    /// </summary>
    void UpdateChatter(double dt)
    {
        if (IsAsleep != chatterAsleep)
        {
            chatterAsleep = IsAsleep;
            chatterTimer = NextChatter();
        }
        if ((chatterTimer -= dt) > 0) return;
        chatterTimer = NextChatter();
        if (IsAsleep) Say(Speech.Purr);
        else if (State is PetState.Resting or PetState.Wandering) Say(Speech.Chatter);
    }

    double NextChatter() => chatterAsleep ? Between(PurrMinSeconds, PurrMaxSeconds) : Between(ChatterMinSeconds, ChatterMaxSeconds);

    // ---- Movimiento ----

    enum MoveResult { Moved, Arrived, Blocked }

    /// <summary>Empieza a seguir el cursor: elige un sitio libre a su alrededor.</summary>
    void StartChase(Vec cursor, ScreenLayout screens)
    {
        State = PetState.Chasing;
        chaseTime = 0;
        PickCursorSpot(cursor, screens);
    }

    void Chase(double dt, Vec cursor, ScreenLayout screens)
    {
        chaseTime += dt;
        Vec goal = GoalFor(cursor, screens, out Wall? wall);
        claimedSpot = goal;

        // Si su sitio ha quedado encima del de otro gato (p. ej. al llegar al borde de la pantalla), busca otro.
        if ((spotCheckTimer -= dt) <= 0 && wall is null && SpotTaken(goal))
        {
            PickCursorSpot(cursor, screens);
            goal = claimedSpot = GoalFor(cursor, screens, out wall);
        }

        switch (MoveTowards(goal, Speed, dt, screens))
        {
            case MoveResult.Arrived when wall is Wall w:
                EnterWallScratch(w, goal);
                break;
            case MoveResult.Arrived:
                if (chaseTime > CaughtAfterSeconds && rng.NextDouble() < 0.5) Say(Speech.Caught);
                EnterRest(cursor, reachedCursor: true);
                TryGreetFriend();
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
    MoveResult MoveTowards(Vec goal, double speed, double dt, ScreenLayout screens, bool running = false)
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
            var direction = DirectionOf(move);
            player.Play(running ? Animations.Run(direction) : Animations.Walk(direction), keepPhase: true);
            return MoveResult.Moved;
        }
        return MoveResult.Blocked;
    }

    /// <summary>
    /// Dónde quiere sentarse respecto al cursor, ya metido en el monitor del cursor. Si el cursor
    /// está fuera de su alcance (sobre la barra de tareas, pegado al borde), va lo más cerca posible
    /// y <paramref name="wall"/> dice qué borde arañar al llegar.
    /// </summary>
    Vec GoalFor(Vec cursor, ScreenLayout screens, out Wall? wall)
    {
        Area area = screens.WorkAreaAt(cursor);
        Vec atCursor = cursor - Half;
        Vec clamped = area.ClampSquare(atCursor, Size);
        wall = (atCursor - clamped).Length >= CursorAtWallBodies * Size ? WallTowards(atCursor, area) : null;
        return wall is null ? area.ClampSquare(cursor + cursorOffset, Size) : clamped;
    }

    /// <summary>
    /// Elige al azar dónde sentarse junto al cursor, sin taparlo y sin pisar el sitio de otro gato.
    /// Busca primero pegado al cursor y, si no queda sitio libre, cada vez un poco más lejos; entre
    /// los libres prefiere, con algo de azar, los que le pillan de camino.
    /// </summary>
    void PickCursorSpot(Vec cursor, ScreenLayout screens)
    {
        Area area = screens.WorkAreaAt(cursor);
        double inner = 0.5 + CursorGapBodies;   // del centro del gato al cursor, para no taparlo
        Vec chosen = area.ClampSquare(cursor + new Vec(CursorGapBodies * Size, CursorGapBodies * Size), Size);
        double chosenApart = double.NegativeInfinity;
        foreach (double spread in new[] { CursorSpotSpreadBodies, 1.2, 2.0, 3.0 })
        {
            Vec? best = null;
            double bestCost = double.PositiveInfinity;
            for (int i = 0; i < 14; i++)
            {
                double angle = rng.NextDouble() * 2 * Math.PI;
                Vec dir = new(Math.Cos(angle), Math.Sin(angle));
                dir *= 1 / Math.Max(Math.Abs(dir.X), Math.Abs(dir.Y));   // contorno cuadrado alrededor del cursor
                Vec spot = area.ClampSquare(cursor + dir * ((inner + rng.NextDouble() * spread) * Size) - Half, Size);
                var body = new Area(spot.X, spot.Y, spot.X + Size, spot.Y + Size);
                if (body.Contains(cursor)) continue;   // pegado al borde, taparía el cursor
                double apart = ClosestApart(spot);
                if (apart < SpotApartBodies * Size)
                {
                    if (apart > chosenApart) { chosen = spot; chosenApart = apart; }   // por si no hay ninguno libre
                    continue;
                }
                double cost = (spot - Position).Length * (0.6 + 0.8 * rng.NextDouble());
                if (cost < bestCost) { best = spot; bestCost = cost; }
            }
            if (best is Vec found) { chosen = found; break; }
        }
        cursorOffset = chosen - cursor;
        claimedSpot = chosen;
        spotCheckTimer = 0.7;
    }

    /// <summary>Distancia "en cuadrado" entre dos esquinas: la mayor de la horizontal y la vertical.</summary>
    static double Apart(Vec a, Vec b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Lo cerca que quedaría <paramref name="spot"/> del sitio que ocupa (o va a ocupar) otro gato.</summary>
    double ClosestApart(Vec spot)
    {
        double closest = double.PositiveInfinity;
        foreach (var o in Others)
            if (o.State != PetState.Dragged) closest = Math.Min(closest, Apart(spot, o.claimedSpot));
        return closest;
    }

    /// <summary>
    /// ¿Su sitio pisa el de otro gato que tiene preferencia? La tienen los que ya están quietos y,
    /// entre dos que te siguen, el de número menor; así solo cambia de sitio uno de los dos.
    /// </summary>
    bool SpotTaken(Vec spot) => Others.Any(o => o.State != PetState.Dragged
        && Apart(spot, o.claimedSpot) < 0.9 * SpotApartBodies * (Size + o.Size) / 2
        && (o.State is not (PetState.Chasing or PetState.WallScratch) || o.Slot < Slot));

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
        napWithFriend = false;
        // Busca un sitio que no esté demasiado cerca, para que el paseo se note, y que no sea el de otro gato.
        for (int i = 0; i < 10; i++)
        {
            Vec spot = screens.RandomSpot(Center, Size, rng);
            wanderTarget = screens.WorkAreaAt(spot + Half).ClampSquare(spot, Size);
            if ((wanderTarget - Position).Length > 2 * Size && ClosestApart(wanderTarget) >= SpotApartBodies * Size) break;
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

    /// <param name="reachedCursor">
    /// Acaba de alcanzar el cursor: si lo tiene pegado, a veces lo araña (al llegar o más tarde).
    /// </param>
    void EnterRest(Vec cursor, bool reachedCursor = false)
    {
        restCursor = cursor;
        if (State == PetState.Resting) return;     // ya estaba en reposo: no reiniciar la animación
        State = PetState.Resting;
        restTimer = Between(3, 10);
        Vec toCursor = cursor - Center;
        bool close = Math.Max(Math.Abs(toCursor.X), Math.Abs(toCursor.Y)) <= ScratchCursorBodies * Size;
        Wall? cursorSide = reachedCursor && close ? WallFacing(toCursor) : null;
        bool scratchFirst = cursorSide is not null && rng.NextDouble() < ScratchCursorOnArrival;
        player.Play(Animations.RandomIdle(rng, cursorSide, scratchFirst));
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
        if (rng.NextDouble() < 0.1) Say(Speech.Purr);
    }

    void RestAWhile(Vec cursor, double min, double max)
    {
        EnterRest(cursor);
        restTimer = Between(min, max);
    }

    void EnterAlert()
    {
        napWithFriend = false;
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

    // ---- Siesta en tu ausencia ----

    void StartNap()
    {
        LeavePlay();
        napWithFriend = false;
        State = PetState.Napping;
        wakeGreetDelay = -1;
        if (!IsAsleep) player.Play(Animations.Sleep);   // bosteza y se duerme (si no dormía ya)
    }

    // ---- Ratos locos y juegos con otros gatos ----

    IEnumerable<PetBrain> Others => friends.Where(f => !ReferenceEquals(f, this));

    /// <summary>Despierto y sin nada especial que hacer: puede darle un rato loco o ganas de jugar.</summary>
    void UpdateUrges(double dt, ScreenLayout screens)
    {
        bool idleAwake = (State == PetState.Resting && !IsAsleep) || State == PetState.Wandering;
        if (!idleAwake) return;

        if ((zoomiesTimer -= dt) <= 0)
        {
            zoomiesTimer = Between(ZoomiesMinSeconds, ZoomiesMaxSeconds);
            StartZoomies(screens);
            return;
        }

        // Si te está siguiendo a ti, no se pone a jugar con los demás.
        if (FollowsCursor || !Others.Any()) return;
        if ((playTimer -= dt) > 0) return;
        playTimer = Between(PlayMinSeconds, PlayMaxSeconds);

        var mate = Others.Where(f => f.CanPlay).MinBy(f => (f.Center - Center).Length);
        if (mate is not null && rng.NextDouble() < 0.7)
        {
            StartPlay(mate);
            return;
        }
        var sleeper = Others.Where(f => f.State == PetState.Resting && f.IsAsleep).MinBy(f => (f.Center - Center).Length);
        if (sleeper is not null && rng.NextDouble() < 0.5) GoNapWith(sleeper, screens);
    }

    bool CanPlay => !Paused && !FollowsCursor && playmate is null
                    && ((State == PetState.Resting && !IsAsleep) || State == PetState.Wandering);

    void StartZoomies(ScreenLayout screens)
    {
        zoomLegs = rng.Next(3, 7);
        zoomTarget = ZoomSpot(screens);
        State = PetState.Zoomies;
        Say(Speech.Zoomies);
    }

    /// <summary>Un sitio al azar de su monitor, lejos de donde está.</summary>
    Vec ZoomSpot(ScreenLayout screens)
    {
        Area area = screens.WorkAreaAt(Center);
        Vec spot = Position;
        for (int i = 0; i < 8; i++)
        {
            spot = area.ClampSquare(new Vec(area.Left + rng.NextDouble() * area.Width,
                                            area.Top + rng.NextDouble() * area.Height), Size);
            if ((spot - Position).Length > 3 * Size) break;
        }
        return spot;
    }

    void StartPlay(PetBrain mate)
    {
        playmate = mate;
        mate.playmate = this;
        State = PetState.PlayChase;
        mate.State = PetState.PlayFlee;
        stateTimer = Between(5, 9);
        mate.stateTimer = stateTimer + 1;
        mate.fleeTarget = mate.Position;   // que elija hacia dónde huir
        Say(Speech.Play);
    }

    void UpdatePlayChase(double dt, Vec cursor, ScreenLayout screens)
    {
        if (FollowsCursor)
        {
            LeavePlay();
            EnterAlert();
            return;
        }
        var mate = playmate;
        if (mate is null || mate.playmate != this || mate.State != PetState.PlayFlee || (stateTimer -= dt) <= 0)
        {
            LeavePlay();
            RestAWhile(cursor, 3, 8);
            return;
        }
        MoveTowards(mate.Position, Speed * PlayChaseSpeedFactor, dt, screens, running: true);
        if ((mate.Center - Center).Length < CatchBodies * Size)
        {
            // ¡Atrapado! Los dos se sientan un rato.
            Say(Speech.Play);
            mate.Say(Speech.Caught2);
            LeavePlay();
            RestAWhile(cursor, 3, 8);
        }
    }

    void UpdatePlayFlee(double dt, Vec cursor, ScreenLayout screens)
    {
        if (FollowsCursor)
        {
            LeavePlay();
            EnterAlert();
            return;
        }
        var chaser = playmate;
        if (chaser is null || chaser.playmate != this || chaser.State != PetState.PlayChase || (stateTimer -= dt) <= 0)
        {
            LeavePlay();
            RestAWhile(cursor, 2, 6);
            return;
        }
        if (MoveTowards(fleeTarget, Speed * PlayFleeSpeedFactor, dt, screens, running: true) != MoveResult.Moved)
            fleeTarget = FleeSpot(chaser, screens);
    }

    /// <summary>Hacia dónde huir: lejos del que la persigue; si está acorralada, a otro sitio al azar.</summary>
    Vec FleeSpot(PetBrain chaser, ScreenLayout screens)
    {
        Area area = screens.WorkAreaAt(Center);
        Vec away = Center - chaser.Center;
        double length = away.Length;
        Vec dir = length > 1e-6 ? away * (1 / length) : new Vec(1, 0);
        Vec sideways = new Vec(-dir.Y, dir.X) * (rng.NextDouble() * 2 - 1);
        Vec spot = area.ClampSquare(Position + (dir + sideways) * (3 * Size), Size);
        if ((spot - Position).Length < Size) spot = ZoomSpot(screens);   // contra la pared: escapa por otro lado
        return spot;
    }

    /// <summary>Deja de jugar; si el otro seguía jugando con ella, también se sienta.</summary>
    void LeavePlay()
    {
        var mate = playmate;
        playmate = null;
        if (mate is null || mate.playmate != this) return;
        mate.playmate = null;
        if (mate.State is PetState.PlayChase or PetState.PlayFlee) mate.RestAWhile(mate.lastCursor, 2, 6);
    }

    /// <summary>Va a dormir junto a otro gato que ya duerme.</summary>
    void GoNapWith(PetBrain sleeper, ScreenLayout screens)
    {
        double side = Center.X <= sleeper.Center.X ? -1 : 1;
        Area area = screens.WorkAreaAt(sleeper.Center);
        // A su lado, el más cercano que esté libre (si los dos están ocupados, no va).
        foreach (double s in new[] { side, -side })
        {
            Vec spot = area.ClampSquare(sleeper.Position + new Vec(s * Size, 0), Size);
            if (ClosestApart(spot) < 0.9 * SpotApartBodies * Size) continue;
            wanderTarget = spot;
            State = PetState.Wandering;
            napWithFriend = true;
            return;
        }
    }

    void NapNextToFriend(Vec cursor)
    {
        napWithFriend = false;
        RestAWhile(cursor, 45, 120);
        player.Play(Animations.Sleep);   // bosteza y se duerme enseguida
    }

    /// <summary>Al llegar junto a otro gato despierto, a veces se saludan.</summary>
    void TryGreetFriend()
    {
        if (greetCooldown > 0 || speech is not null) return;   // no pisa lo que ya iba a decir
        var near = Others.FirstOrDefault(f => !f.IsAsleep && f.greetCooldown <= 0
            && f.State is PetState.Resting or PetState.Wandering or PetState.Chasing
            && (f.Center - Center).Length < GreetBodies * Size);
        if (near is null) return;
        greetCooldown = Between(60, 150);
        near.greetCooldown = Between(60, 150);
        if (rng.NextDouble() < 0.5)
        {
            Say(Speech.Friend);
            if (near.speech is null) near.Say(Speech.Friend);
        }
    }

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
