// Simulación de PetBrain: mueve el cursor, el tiempo y los monitores "a mano" y comprueba
// lo que hace la mascota. No abre ventanas, así que es rápida y siempre da el mismo resultado.

using Desky.Pet;
int fails = 0;
void Check(bool ok, string what) { Console.WriteLine((ok ? "OK   " : "FAIL ") + what); if (!ok) fails++; }
const double dt = 1.0 / 60;
var one = ScreenLayout.Single(new Area(0, 0, 1920, 1040));
PetBrain b = null!;
ScreenLayout scr = one;
bool bedtime = false;
bool insideAlways = true;
var speeches = new List<string>();
double Run(Vec cursor, double seconds, Func<bool>? until = null)
{
    double t = 0;
    while (t < seconds)
    {
        b.Update(dt, cursor, scr, bedtime); t += dt;
        if (b.TakeSpeech() is string s) speeches.Add(s);
        if (b.State != PetState.Dragged && !scr.InWorkArea(b.Position + new Vec(b.Size / 2, b.Size / 2))) insideAlways = false;
        if (until?.Invoke() == true) break;
    }
    return t;
}
// Junto al cursor: sin taparlo y a menos de 1,5 cuerpos (en cuadrado) de su centro.
static double Apart(Vec a, Vec b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
bool Beside(PetBrain p, Vec c) =>
    !new Area(p.Position.X, p.Position.Y, p.Position.X + p.Size, p.Position.Y + p.Size).Contains(c)
    && Apart(p.Position + new Vec(p.Size / 2, p.Size / 2), c) <= 1.5 * p.Size;
// La menor distancia (en cuadrado, en cuerpos) entre dos gatos cualesquiera.
double ClosestPair(IReadOnlyList<PetBrain> g)
{
    double m = double.PositiveInfinity;
    for (int i = 0; i < g.Count; i++) for (int j = i + 1; j < g.Count; j++) m = Math.Min(m, Apart(g[i].Position, g[j].Position) / g[i].Size);
    return m;
}

Console.WriteLine("== Seguir (como EkoNeko)");
b = new PetBrain(1) { Size = 64, Behavior = Behavior.Follow };
var c0 = new Vec(900, 500);
b.Reset(new Vec(928, 400), c0, scr);
Run(c0, 2);
Check(b.State == PetState.Resting, "reposo inicial estable");
var c1 = new Vec(1300, 100);
Run(c1, 0.1);
Check(b.State == PetState.Alert, "se despierta con alerta");
Run(c1, 0.5);
Check(b.Sprite.StartsWith("MovSupDer"), $"diagonal arriba-derecha → MovSupDer ({b.Sprite})");
Run(c1, 10, () => b.State != PetState.Chasing);
Check(b.State == PetState.Resting && Beside(b, c1), $"llega junto al cursor y descansa ({b.Position})");
var dirs = new (Vec v, string s)[] { (new(1,0),"MovDer"), (new(0,-1),"MovSup"), (new(0,1),"MovInf"), (new(-1,0),"MovIsq"), (new(1,1),"MovInfDer"), (new(-1,1),"MovInfIsq"), (new(-1,-1),"MovSupIsq"), (new(1,-1),"MovSupDer") };
Check(dirs.All(d => Animations.Walk(PetBrain.DirectionOf(d.v)).Frames[0].Sprite == d.s + "1"), "las 8 direcciones usan el sprite correcto");
Run(c1 + new Vec(10, 10), 1);
Check(b.State == PetState.Resting, "movimiento pequeño no la despierta");
double tt = 0; while (tt < 60 && !b.IsAsleep) { b.Update(dt, c1 + new Vec(10, 10), scr); tt += dt; }
Check(b.IsAsleep, $"en reposo acaba durmiéndose ({tt:F0} s)");
// Dormido, al alejar el cursor a veces se despierta y a veces sigue durmiendo.
int woke = 0, slept = 0; bool wakesLater = true;
for (int seed = 100; seed < 160; seed++)
{
    b = new PetBrain(seed) { Size = 64, Behavior = Behavior.Follow };
    var home = new Vec(900, 500);
    b.Reset(new Vec(908, 508), home, scr);
    Run(home, 60, () => b.IsAsleep);
    Run(home + new Vec(300, 0), 1);
    if (b.State == PetState.Resting && b.IsAsleep)
    {
        slept++;
        // Si sigue durmiendo y el cursor se sigue moviendo, tarde o temprano se despierta.
        bool up = false;
        for (int k = 1; k <= 30 && !up; k++) { Run(home + new Vec(300 + 50 * k, 0), 1); up = b.State != PetState.Resting; }
        wakesLater &= up;
    }
    else woke++;
}
Check(woke >= 15 && slept >= 15, $"dormido, al alejar el cursor: {woke} se despiertan, {slept} siguen durmiendo (de 60)");
Check(wakesLater, "si sigue durmiendo, al seguir moviendo el cursor acaba despertándose");
// El reposo es distinto cada vez, pero siempre termina durmiendo y usa todos los gestos.
var idleRng = new Random(7);
var idles = Enumerable.Range(0, 50).Select(_ => Animations.RandomIdle(idleRng)).ToList();
var idleSigs = idles.Select(a => string.Join(",", a.Frames.Select(f => f.Sprite))).ToList();
Check(idleSigs.Distinct().Count() >= 45, $"secuencias de reposo variadas ({idleSigs.Distinct().Count()} distintas de 50)");
Check(idles.All(a => a.Frames.Skip(a.LoopFrom).All(f => f.Sprite.StartsWith("Neko_dormido"))), "todas acaban en bucle de dormir");
var idleSeen = idles.SelectMany(a => a.Frames).Select(f => f.Sprite).ToHashSet();
Check(idleSeen.IsSupersetOf(new[]{"Eko_stand","Eko_lame","Eko_rasca","Eko_rasca2","Eko_bostezo","Neko_dormido1","Neko_dormido2"}), "usa lamerse, rascarse, bostezar y dormir");
Check(idles.All(a => a.Frames.All(f => !f.Sprite.StartsWith("Rasca"))), "sin el cursor pegado, el reposo nunca araña");
// Con el cursor pegado: a veces lo araña, hacia su lado y con los gestos de arañar la pared.
var nearIdles = Enumerable.Range(0, 200).Select(i => Animations.RandomIdle(idleRng, Wall.Left, scratchFirst: i % 3 == 0)).ToList();
bool ScratchesCursor(Animation a) => a.Frames.Any(f => f.Sprite.StartsWith("Rasca"));
Check(nearIdles.Where(ScratchesCursor).All(a => a.Frames.Where(f => f.Sprite.StartsWith("Rasca")).All(f => f.Sprite.StartsWith("RascaIsq")))
      && nearIdles.Where((_, i) => i % 3 == 0).All(a => a.Frames.Skip(1).First().Sprite.StartsWith("RascaIsq"))
      && nearIdles.Count(ScratchesCursor) is > 90 and < 190
      && nearIdles.All(a => a.Frames.Skip(a.LoopFrom).All(f => f.Sprite.StartsWith("Neko_dormido"))),
    $"con el cursor a la izquierda, a veces lo araña hacia la izquierda ({nearIdles.Count(ScratchesCursor)} de 200 reposos)");
var untilSleep = idles.Select(a => a.Frames.Take(a.LoopFrom).Sum(f => f.Seconds)).ToList();
Check(untilSleep.Min() > 4 && untilSleep.Max() < 60, $"tarda en dormirse entre {untilSleep.Min():F0} y {untilSleep.Max():F0} s");
var c3 = new Vec(c1.X, 1070);
Run(c3, 0.6); Run(c3, 10, () => b.State != PetState.Chasing);
Check(b.State == PetState.WallScratch && b.Sprite.StartsWith("RascaInf"), $"cursor en la barra de tareas → araña abajo ({b.Sprite})");
Run(c3, 4.1);
Check(b.State == PetState.Resting, "tras arañar descansa");
var c4 = new Vec(1919, 300);
Run(c4, 0.6); Run(c4, 15, () => b.State != PetState.Chasing);
Check(b.State == PetState.WallScratch && b.Sprite.StartsWith("RascaDer"), $"borde derecho → RascaDer ({b.Sprite})");
b.Poke(c4);
Check(b.Paused && b.State == PetState.Resting && b.TakeSpeech() != null, "clic → pausa y dice algo");
Run(new Vec(100, 100), 2);
Check(b.State == PetState.Resting, "en pausa no persigue");
b.Poke(new Vec(100, 100));
Check(b.State == PetState.Alert, "otro clic → alerta");
Run(new Vec(100, 100), 15, () => b.State == PetState.Resting);
Check(Beside(b, new Vec(100, 100)), "y llega al cursor");
b.Reset(new Vec(5000, -300), c4, scr);
Check(b.Position == new Vec(1920 - 64, 0), "Reset fuera de pantalla queda dentro");
b.Size = 128; b.Update(dt, c4, scr);
Check(b.Position.X <= 1920 - 128, "al crecer sigue dentro");

Console.WriteLine("== Varios monitores");
var twoAligned = new ScreenLayout([
    new Display(new Area(0, 0, 1920, 1080), new Area(0, 0, 1920, 1040)),
    new Display(new Area(1920, 0, 3840, 1080), new Area(1920, 0, 3840, 1080))]);
scr = twoAligned; insideAlways = true;
b = new PetBrain(2) { Size = 64, Behavior = Behavior.Follow };
b.Reset(new Vec(900, 500), new Vec(900, 500), scr);
var cm = new Vec(3000, 700);
Run(cm, 0.6); Run(cm, 20, () => b.State != PetState.Chasing);
Check(b.State == PetState.Resting && Beside(b, cm), $"cruza al segundo monitor ({b.Position})");
Check(insideAlways, "nunca sale de las áreas de trabajo");
var cmBar = new Vec(1000, 1070);   // barra de tareas del monitor 1
Run(cmBar, 0.6); Run(cmBar, 20, () => b.State != PetState.Chasing);
Check(b.Sprite.StartsWith("RascaInf") && b.Position.X < 1920, $"vuelve al monitor 1 y araña sobre su barra ({b.Position}, {b.Sprite})");

var misaligned = new ScreenLayout([
    new Display(new Area(0, 0, 1920, 1080), new Area(0, 0, 1920, 1040)),
    new Display(new Area(1920, 300, 3200, 1020), new Area(1920, 300, 3200, 1020))]);
scr = misaligned; insideAlways = true;
b = new PetBrain(3) { Size = 64, Behavior = Behavior.Follow };
b.Reset(new Vec(1800, 10), new Vec(1800, 10), scr);
var cg = new Vec(2100, 320);
Run(cg, 0.6); Run(cg, 20, () => b.State != PetState.Chasing);
Check(b.State == PetState.Resting && Beside(b, cg), $"monitores desalineados: rodea el hueco y llega ({b.State}, {b.Position})");
Check(insideAlways, "y nunca pisa el hueco");

Console.WriteLine("== Merodear");
scr = twoAligned; insideAlways = true;
b = new PetBrain(4) { Size = 64, Behavior = Behavior.Wander };
b.Reset(new Vec(900, 500), new Vec(10, 10), scr);
var states = new HashSet<PetState>(); var spots = new HashSet<(int, int)>();
for (int i = 0; i < 60 * 180; i++) { b.Update(dt, new Vec(10 + i % 50, 10), scr); states.Add(b.State); spots.Add(((int)b.Position.X / 200, (int)b.Position.Y / 200)); }
Check(states.Contains(PetState.Wandering) && !states.Contains(PetState.Chasing), $"pasea y no persigue: {string.Join(",", states)}");
Check(spots.Count >= 8, $"recorre la pantalla ({spots.Count} zonas visitadas)");
Check(spots.Any(s => s.Item1 * 200 >= 1920), "a veces pasa al otro monitor");
Check(insideAlways, "siempre dentro de las pantallas");

Console.WriteLine("== Natural (alterna)");
scr = one;
b = new PetBrain(5) { Size = 64, Behavior = Behavior.Natural };
b.Reset(new Vec(900, 500), new Vec(900, 500), scr);
var moods = new List<(double t, Mood m)>(); Mood last = b.Mood; double time = 0;
var cn = new Vec(900, 500);
for (int i = 0; i < 60 * 600; i++) { b.Update(dt, cn, scr); time += dt; if (b.Mood != last) { moods.Add((time, b.Mood)); last = b.Mood; } }
Check(moods.Count >= 4, $"cambia de humor varias veces en 10 min ({moods.Count} cambios: {string.Join(" ", moods.Select(m => $"{m.t:F0}s→{m.m}"))})");
// curiosidad: en modo merodear, mover el cursor rápido cerca la atrae
while (b.Mood != Mood.Wander) b.Update(dt, cn, scr);
var far = b.Position + new Vec(200, 0);   // a unos 3 cuerpos: demasiado lejos para llamarle la atención
b.Update(dt, far, scr); b.Update(dt, far + new Vec(40, 0), scr);
Check(b.Mood == Mood.Wander, $"cursor rápido a 3 cuerpos → sigue paseando ({b.Mood})");
b.TakeSpeech();
speeches.Clear();
var near = b.Position + new Vec(100, 0);
b.Update(dt, near, scr); b.Update(dt, near + new Vec(40, 0), scr);
if (b.TakeSpeech() is string sp) speeches.Add(sp);
Check(b.Mood == Mood.Follow && speeches.Any(s => Speech.Curious.Contains(s)), $"cursor rápido cerca → curiosidad ({b.Mood}, {string.Join("|", speeches)})");

Console.WriteLine("== Horario de sueño");
scr = one;
b = new PetBrain(6) { Size = 64, Behavior = Behavior.Natural, Slot = 1, BedCorner = Corner.BottomRight };
b.Reset(new Vec(300, 300), new Vec(300, 300), scr);
bedtime = true; speeches.Clear();
Run(new Vec(500, 500), 30, () => b.State == PetState.Sleeping);
Check(b.State == PetState.Sleeping, "a la hora de dormir va a su esquina y duerme");
Check(b.Position == new Vec(1920 - 64 - 64, 1040 - 64), $"esquina inferior derecha, en el hueco de la mascota 1 ({b.Position})");
Check(speeches.Any(s => Speech.GoodNight.Contains(s)), "dice buenas noches");
Run(new Vec(100, 100), 5);
Check(b.State == PetState.Sleeping, "ignora el cursor mientras duerme");
Run(new Vec(100, 100), 3);
Check(b.IsAsleep, "con sprite de dormir");
b.Poke(new Vec(100, 100));
Check(!b.Paused && Speech.LeaveMeAlone.Contains(b.TakeSpeech()!), "clic mientras duerme: protesta pero sigue durmiendo");
// Dormido no maúlla: solo ronronea, y muy de vez en cuando.
speeches.Clear();
Run(new Vec(100, 100), 60 * 60);
Check(b.State == PetState.Sleeping && speeches.All(s => Speech.Purr.Contains(s)) && speeches.Count is >= 5 and <= 25
      && Speech.Purr.Concat(Speech.LeaveMeAlone).All(s => s.StartsWith("prrr", StringComparison.Ordinal)),
    $"una hora dormido: solo ronronea, {speeches.Count} veces ({string.Join(" ", speeches.Distinct())})");
var sleepers = Enumerable.Range(0, 8).Select(i => new PetBrain(200 + i) { Size = 64, Behavior = Behavior.Natural, Slot = i }).ToList();
foreach (var p in sleepers) p.Reset(new Vec(300 + 80 * p.Slot, 300), new Vec(300, 300), scr);
var sleepSaid = new List<string>();
double firstPurr = double.PositiveInfinity, asleepFor = 0;
for (int i = 0; i < 60 * 60 * 30; i++)
{
    foreach (var p in sleepers)
    {
        p.Update(dt, new Vec(1500, 900), scr, bedtime: true, friends: sleepers);
        if (p.TakeSpeech() is string said && p.IsAsleep) { sleepSaid.Add(said); firstPurr = Math.Min(firstPurr, asleepFor); }
    }
    if (sleepers.All(p => p.IsAsleep)) asleepFor += dt;
}
Check(sleepSaid.All(s => Speech.Purr.Contains(s)) && sleepSaid.Count > 0 && firstPurr > 60,
    $"ocho gatos dormidos 30 min: solo ronroneos ({sleepSaid.Count}), el primero a los {firstPurr:F0} s de dormirse");
bedtime = false; speeches.Clear();
Run(new Vec(100, 100), 0.1);
Check(b.State == PetState.Resting && speeches.Any(s => Speech.GoodMorning.Contains(s)), "al terminar el horario se despierta");

// Despierto (paseando a su aire): un maullido espontáneo como mucho cada 65–180 s.
var calm = new PetBrain(41) { Size = 64, Behavior = Behavior.Wander };
calm.Reset(new Vec(600, 400), new Vec(900, 600), scr);
var calmSaid = new List<double>();
for (int i = 0; i < 60 * 60 * 60; i++)
{
    calm.Update(dt, new Vec(900, 600), scr);
    if (calm.TakeSpeech() is string said && Speech.Chatter.Contains(said)) calmSaid.Add(i * dt);
}
var gaps = calmSaid.Zip(calmSaid.Skip(1), (x, y) => y - x).ToList();
Check(gaps.Count >= 8 && gaps.All(g => g >= 65 - 0.1) && gaps.Average() >= 122,
    $"maullidos espontáneos: el más seguido a {(gaps.Count > 0 ? gaps.Min() : 0):F0} s, media {(gaps.Count > 0 ? gaps.Average() : 0):F0} s ({calmSaid.Count} en una hora paseando)");
bedtime = false;
var sch = new SleepSchedule { Enabled = true, Start = new(23, 0), End = new(7, 0) };
Check(sch.IsBedtime(new(23, 30)) && sch.IsBedtime(new(6, 59)) && !sch.IsBedtime(new(7, 0)) && !sch.IsBedtime(new(12, 0)), "horario que cruza medianoche");
var sch2 = new SleepSchedule { Enabled = true, Start = new(13, 0), End = new(15, 0) };
Check(sch2.IsBedtime(new(14, 0)) && !sch2.IsBedtime(new(15, 0)) && !sch2.IsBedtime(new(12, 59)), "horario de siesta");
Check(!new SleepSchedule { Enabled = false }.IsBedtime(new(23, 30)), "desactivado nunca duerme");

Console.WriteLine("== Arrastrar");
b = new PetBrain(7) { Size = 64, Behavior = Behavior.Follow };
b.Reset(new Vec(500, 500), new Vec(500, 500), scr);
var grab = new Vec(530, 530);
b.BeginDrag(grab);
Check(b.State == PetState.Dragged && b.Sprite == "Eko_alert", "al agarrarla pone cara de susto");
Run(new Vec(1230, 330), 0.2);
Check(b.Position == new Vec(1200, 300), $"la mascota sigue al cursor sin saltar ({b.Position})");
Run(new Vec(5000, 5000), 0.1);
b.EndDrag(new Vec(5000, 5000), scr);
Check(b.State == PetState.Resting && scr.InWorkArea(b.Position + new Vec(32, 32)), $"al soltarla fuera queda dentro ({b.Position})");
b.BeginDrag(b.Position + new Vec(30, 30)); Run(new Vec(830, 630), 0.1); b.EndDrag(new Vec(830, 630), scr);
var dropped = b.Position;
Run(new Vec(200, 200), 2.5);
Check(b.State == PetState.Resting && b.Position == dropped, "tras soltarla se queda un momento aunque muevas el cursor");
Run(new Vec(200, 200), 1.5);
Check(b.State is PetState.Alert or PetState.Chasing, "luego vuelve a seguirte");

Console.WriteLine("== Varias mascotas y bocadillos");
var pets = Enumerable.Range(0, 4).Select(i => new PetBrain(10 + i) { Size = 64, Behavior = Behavior.Follow, Slot = i }).ToList();
foreach (var p in pets) p.Reset(new Vec(900, 500), new Vec(900, 500), scr);
var cp = new Vec(1000, 600);
for (int i = 0; i < 60 * 15; i++) foreach (var p in pets) p.Update(dt, cp, scr, friends: pets);
var rects = pets.Select(p => new Area(p.Position.X, p.Position.Y, p.Position.X + 64, p.Position.Y + 64)).ToList();
Check(rects.All(r => !r.Contains(cp)), "ninguna tapa el cursor");
Check(ClosestPair(pets) >= 0.8 && pets.All(p => Apart(p.Position + new Vec(32, 32), cp) < 3 * 64),
    $"salen del mismo sitio y se sientan cerca del cursor sin montarse ({ClosestPair(pets):F2} cuerpos): {string.Join(" ", pets.Select(p => p.Position))}");

// Cada gato adicional va un poco más rápido o más lento: no se mueven todos a la vez.
var varRng = new Random(5);
var variations = Enumerable.Range(0, 200).Select(_ => PetBrain.RandomSpeedVariation(varRng)).ToList();
Check(variations.All(v => Math.Abs(v - 1) >= 0.03 - 1e-9 && Math.Abs(v - 1) <= 0.12 + 1e-9)
      && variations.Any(v => v < 1) && variations.Any(v => v > 1),
    $"variación de velocidad entre un 3 % y un 12 %, más rápida o más lenta ({variations.Min():F3}…{variations.Max():F3})");
var slow = new PetBrain(16) { Size = 64, Behavior = Behavior.Follow, SpeedVariation = 0.9 };
var fast = new PetBrain(17) { Size = 64, Behavior = Behavior.Follow, SpeedVariation = 1.1 };
slow.Reset(new Vec(300, 500), new Vec(300, 500), scr); fast.Reset(new Vec(300, 600), new Vec(300, 600), scr);
for (int i = 0; i < 60; i++) { slow.Update(dt, new Vec(1700, 500), scr); fast.Update(dt, new Vec(1700, 600), scr); }
double slowRan = slow.Position.X - 300, fastRan = fast.Position.X - 300;
Check(fastRan > slowRan * 1.15, $"el gato más rápido avanza más ({fastRan:F0} px frente a {slowRan:F0} px en 1 s)");

// Al alcanzar el cursor a veces lo araña, siempre hacia donde está el cursor.
int arrivals = 0, scratchedAtArrival = 0, scratchedAnyway = 0, wrongSide = 0;
var sc = new PetBrain(77) { Size = 64, Behavior = Behavior.Follow };
var scCursor = new Vec(960, 540);
sc.Reset(new Vec(300, 300), scCursor, scr);
for (int round = 0; round < 60; round++)
{
    scCursor = new Vec(400 + (round * 397) % 1100, 250 + (round * 211) % 600);
    for (int i = 0; i < 60 * 5 && sc.State != PetState.Chasing; i++) sc.Update(dt, scCursor, scr);   // se da cuenta y sale
    for (int i = 0; i < 60 * 20 && sc.State != PetState.Resting; i++) sc.Update(dt, scCursor, scr);
    if (sc.State != PetState.Resting) continue;
    arrivals++;
    bool early = false, any = false;
    for (int i = 0; i < 60 * 25 && sc.State == PetState.Resting; i++)
    {
        sc.Update(dt, scCursor, scr);
        if (!sc.Sprite.StartsWith("Rasca")) continue;
        any = true; if (i < 60 * 2) early = true;
        Vec d = scCursor - (sc.Position + new Vec(32, 32));
        string side = Math.Abs(d.X) >= Math.Abs(d.Y) ? (d.X >= 0 ? "RascaDer" : "RascaIsq") : (d.Y >= 0 ? "RascaInf" : "RascaSup");
        if (!sc.Sprite.StartsWith(side)) wrongSide++;
    }
    if (early) scratchedAtArrival++;
    if (any) scratchedAnyway++;
    while (sc.TakeSpeech() is not null) { }
}
Check(arrivals >= 50 && scratchedAtArrival >= arrivals / 15 && scratchedAtArrival <= arrivals / 2 && scratchedAnyway < arrivals * 0.6 && wrongSide == 0,
    $"al alcanzar el cursor: lo araña nada más llegar {scratchedAtArrival} de {arrivals} veces, alguna vez en el reposo {scratchedAnyway}; siempre hacia el cursor");

// Modo Natural con varios gatos: cuantos más te siguen, menos ganas tienen los demás de unirse.
(double Share, double AllAtOnce) FollowShare(int n)
{
    var cats = Enumerable.Range(0, n).Select(i => new PetBrain(300 + i) { Size = 64, Behavior = Behavior.Natural, Slot = i }).ToList();
    foreach (var c in cats) c.Reset(new Vec(200 + 130 * c.Slot, 400), new Vec(900, 500), scr);
    var path = new Random(9); var cur = new Vec(900, 500); var target = cur;
    double following = 0, all = 0, frames = 0;
    for (int i = 0; i < 30 * 60 * 90; i++)   // hora y media: los momentos de todos juntos son pocos
    {
        if (i % (30 * 8) == 0) target = new Vec(150 + path.NextDouble() * 1600, 150 + path.NextDouble() * 750);
        var d = target - cur; if (d.Length > 12) cur += d * (12 / d.Length);
        foreach (var c in cats) { c.Update(1 / 30.0, cur, scr, friends: cats); c.TakeSpeech(); }
        int now = cats.Count(c => c.Mood == Mood.Follow);
        following += now; frames++; if (now == n) all++;
    }
    return (following / frames / n, all / frames);
}
var solo = FollowShare(1);
var eightShare = FollowShare(8);
Check(solo.Share > 0.5 && eightShare.Share < 0.5 && eightShare.AllAtOnce is > 0.002 and < 0.08,
    $"natural: un gato solo te sigue el {solo.Share:P0} del tiempo; con ocho, cada uno el {eightShare.Share:P0} y todos a la vez el {eightShare.AllAtOnce:P1}");

// Cada vez elige un sitio distinto alrededor del cursor, no siempre el mismo lado.
var lone = new PetBrain(15) { Size = 64, Behavior = Behavior.Follow };
var cl = new Vec(900, 500);
lone.Reset(cl, cl, scr);
var sides = new HashSet<(int, int)>(); bool allBeside = true;
for (int k = 0; k < 16; k++)
{
    cl = new Vec(k % 2 == 0 ? 600 : 1300, k % 4 < 2 ? 300 : 700);
    for (int i = 0; i < 60 * 12 && !(lone.State == PetState.Resting && Beside(lone, cl)); i++) lone.Update(dt, cl, scr);
    if (!Beside(lone, cl)) allBeside = false;
    var rel = lone.Position + new Vec(32, 32) - cl;
    sides.Add((Math.Sign(Math.Round(rel.X / 20)), Math.Sign(Math.Round(rel.Y / 20))));
}
Check(allBeside && sides.Count >= 5, $"se sienta en sitios distintos junto al cursor ({sides.Count} posiciones distintas de 8 en 16 persecuciones)");

// Ocho gatos siguiendo un cursor que no para: al pararse, cada uno en su sitio, sin pisarse.
var eight = Enumerable.Range(0, 8).Select(i => new PetBrain(80 + i) { Size = 64, Behavior = Behavior.Follow, Slot = i }).ToList();
for (int i = 0; i < 8; i++) eight[i].Reset(new Vec(200 + 200 * i, 200 + 80 * (i % 3)), new Vec(0, 0), scr);
var path = new Random(3);
var ce = new Vec(960, 520);
for (int i = 0; i < 60 * 60; i++)
{
    if (i % (60 * 6) == 0) ce = new Vec(200 + path.NextDouble() * 1500, 150 + path.NextDouble() * 750);
    if (i % (60 * 6) < 60 * 2) ce += new Vec(Math.Cos(i / 40.0) * 4, Math.Sin(i / 55.0) * 3);   // a ratos el cursor se mueve
    ce = new Vec(Math.Clamp(ce.X, 0, 1919), Math.Clamp(ce.Y, 0, 1039));
    foreach (var p in eight) p.Update(dt, ce, scr, friends: eight);
}
for (int i = 0; i < 60 * 15; i++) foreach (var p in eight) p.Update(dt, ce, scr, friends: eight);
Check(ClosestPair(eight) >= 0.85 && eight.All(p => p.State == PetState.Resting || p.IsAsleep)
      && eight.All(p => Apart(p.Position + new Vec(32, 32), ce) < 3 * 64),
    $"ocho gatos: al parar el cursor, cada uno en su sitio cerca de él sin pisarse ({ClosestPair(eight):F2} cuerpos)");

// Doce gatos (el máximo) salen del mismo sitio: todos encuentran sitio cerca del cursor sin pisarse.
var twelve = Enumerable.Range(0, 12).Select(i => new PetBrain(160 + i) { Size = 64, Behavior = Behavior.Follow, Slot = i }).ToList();
foreach (var p in twelve) p.Reset(new Vec(700, 400), new Vec(700, 400), scr);
var c12 = new Vec(1000, 550);
for (int i = 0; i < 60 * 20; i++) foreach (var p in twelve) p.Update(dt, c12, scr, friends: twelve);
Check(ClosestPair(twelve) >= 0.85 && twelve.All(p => !new Area(p.Position.X, p.Position.Y, p.Position.X + 64, p.Position.Y + 64).Contains(c12))
      && twelve.All(p => Apart(p.Position + new Vec(32, 32), c12) < 4 * 64),
    $"doce gatos: todos se sientan cerca del cursor sin pisarse ni taparlo ({ClosestPair(twelve):F2} cuerpos; el más lejano a {twelve.Max(p => Apart(p.Position + new Vec(32, 32), c12)) / 64:F1} cuerpos)");

// Con el cursor sobre la barra de tareas, se juntan abajo; uno araña y los demás se sientan cerca sin pisarse.
var cbar = new Vec(1000, 1065);
int scratching = 0;
var bar8 = Enumerable.Range(0, 8).Select(i => new PetBrain(120 + i) { Size = 64, Behavior = Behavior.Follow, Slot = i }).ToList();
for (int i = 0; i < 8; i++) bar8[i].Reset(new Vec(500 + 110 * i, 500 + 60 * (i % 3)), new Vec(0, 0), scr);
for (int i = 0; i < 60 * 12; i++)
{
    foreach (var p in bar8) p.Update(dt, cbar, scr, friends: bar8);
    scratching = Math.Max(scratching, bar8.Count(p => p.State == PetState.WallScratch));
}
Check(scratching >= 1 && bar8.All(p => p.State != PetState.Chasing) && bar8.All(p => Apart(p.Position + new Vec(32, 32), cbar) < 2 * 64),
    $"cursor en la barra de tareas: se acercan todo lo posible y arañan el borde ({scratching} a la vez)");

b = new PetBrain(20) { Size = 64, Behavior = Behavior.Natural }; b.Reset(new Vec(500, 500), new Vec(500, 500), scr);
speeches.Clear(); Run(new Vec(500, 500), 1800);
Check(speeches.Count >= 3, $"habla de vez en cuando ({speeches.Count} bocadillos en 30 min: {string.Join(" | ", speeches.Take(6))}…)");

Console.WriteLine("== Siesta cuando no estás");
scr = one;
b = new PetBrain(30) { Size = 64, Behavior = Behavior.Follow };
var ca = new Vec(800, 400);
b.Reset(new Vec(808, 408), ca, scr);
Run(ca, 1);
for (int i = 0; i < 60 * 4; i++) b.Update(dt, ca, scr, away: true);
Check(b.State == PetState.Napping && b.IsAsleep, $"sin tocar el ordenador se duerme donde está ({b.State}, {b.Sprite})");
var napAt = b.Position;
for (int i = 0; i < 60 * 30; i++) b.Update(dt, ca + new Vec(300, 0), scr, away: true);
Check(b.State == PetState.Napping && b.Position == napAt, "mientras no estás sigue durmiendo aunque el cursor se mueva");
speeches.Clear();
Run(ca + new Vec(300, 0), 2.5);
Check(b.State is PetState.Alert or PetState.Chasing && speeches.Any(s => Speech.WelcomeBack.Contains(s)),
    $"al volver se despierta, saluda y te sigue ({b.State}, {string.Join("|", speeches)})");
var pz = new PetBrain(31) { Size = 64, Behavior = Behavior.Follow };
pz.Reset(new Vec(808, 408), ca, scr); pz.SetPaused(true, ca);
for (int i = 0; i < 60 * 3; i++) pz.Update(dt, ca, scr, away: true);
Check(pz.State == PetState.Resting, "en pausa no se echa la siesta");

Console.WriteLine("== Ratos locos");
b = new PetBrain(40) { Size = 64, Behavior = Behavior.Wander };
b.Reset(new Vec(900, 500), new Vec(0, 0), scr);
insideAlways = true;
double zoomTime = 0, longestZoom = 0, zoomMaxStep = 0, walkMaxStep = 0; int zoomRuns = 0;
for (int i = 0; i < 60 * 60 * 30; i++)
{
    var before = b.Position; var stateBefore = b.State;
    b.Update(dt, new Vec(0, 0), scr);
    double stepLen = (b.Position - before).Length;
    if (b.State == PetState.Zoomies)
    {
        if (stateBefore != PetState.Zoomies) { zoomRuns++; zoomTime = 0; }
        zoomTime += dt; longestZoom = Math.Max(longestZoom, zoomTime); zoomMaxStep = Math.Max(zoomMaxStep, stepLen);
    }
    else if (b.State == PetState.Wandering) walkMaxStep = Math.Max(walkMaxStep, stepLen);
    if (!scr.InWorkArea(b.Position + new Vec(32, 32))) insideAlways = false;
}
Check(zoomRuns >= 3, $"de vez en cuando le da un rato loco ({zoomRuns} en 30 min)");
Check(zoomMaxStep > 3 * walkMaxStep, $"en el rato loco corre mucho más rápido ({zoomMaxStep * 60:F0} px/s frente a {walkMaxStep * 60:F0})");
Check(longestZoom < 20, $"el rato loco se le pasa ({longestZoom:F1} s el más largo)");
Check(insideAlways, "siempre dentro de la pantalla");
var zf = new PetBrain(41) { Size = 64, Behavior = Behavior.Follow };
var cz = new Vec(900, 500);
zf.Reset(new Vec(908, 508), cz, scr);
// Con el cursor siempre quieto se dormiría para siempre: se mueve un poco cada 40 s.
bool zfZoomed = false, zfBack = false;
for (int i = 0; i < 60 * 60 * 60 && !zfBack; i++)
{
    if (i % (60 * 40) == 0) cz = new Vec(cz.X == 900 ? 1100 : 900, 500);
    zf.Update(dt, cz, scr);
    if (zf.State == PetState.Zoomies) zfZoomed = true;
    else if (zfZoomed && zf.State == PetState.Resting && Beside(zf, cz)) zfBack = true;
}
Check(zfZoomed && zfBack, $"siguiéndote, tras el rato loco vuelve junto al cursor (rato loco: {zfZoomed})");

Console.WriteLine("== Gatos juntos");
var ga = new PetBrain(50) { Size = 64, Behavior = Behavior.Wander, Slot = 0 };
var gb = new PetBrain(51) { Size = 64, Behavior = Behavior.Wander, Slot = 1 };
var gang = new List<PetBrain> { ga, gb };
ga.Reset(new Vec(400, 400), new Vec(0, 0), scr); gb.Reset(new Vec(1200, 600), new Vec(0, 0), scr);
int plays = 0, catches = 0, friendly = 0; double playFor = 0, longestPlay = 0; bool chaseFleeMatch = true;
for (int i = 0; i < 60 * 60 * 20; i++)
{
    bool wasPlaying = ga.State is PetState.PlayChase or PetState.PlayFlee;
    foreach (var g in gang) g.Update(dt, new Vec(0, 0), scr, friends: gang);
    foreach (var g in gang) if (g.TakeSpeech() is string said) { if (Speech.Caught2.Contains(said)) catches++; if (Speech.Friend.Contains(said)) friendly++; }
    bool playing = ga.State is PetState.PlayChase or PetState.PlayFlee;
    if (playing && !wasPlaying) { plays++; playFor = 0; }
    if (playing) { playFor += dt; longestPlay = Math.Max(longestPlay, playFor); }
    if (ga.State == PetState.PlayChase && gb.State != PetState.PlayFlee) chaseFleeMatch = false;
    if (gb.State == PetState.PlayChase && ga.State != PetState.PlayFlee) chaseFleeMatch = false;
}
Check(plays >= 5, $"a veces juegan a perseguirse ({plays} veces en 20 min, {catches} atrapados)");
Check(chaseFleeMatch, "cuando uno persigue, el otro huye");
Check(longestPlay < 12, $"el juego termina ({longestPlay:F1} s el más largo)");
Check(friendly >= 1, $"a veces se saludan ({friendly} saludos)");
// Uno duerme junto al cursor; el otro, paseando, a veces va a dormir a su lado.
var sa = new PetBrain(60) { Size = 64, Behavior = Behavior.Follow, Slot = 0 };
var sb = new PetBrain(61) { Size = 64, Behavior = Behavior.Wander, Slot = 1 };
var duo = new List<PetBrain> { sa, sb };
var cs = new Vec(1000, 500);
sa.Reset(new Vec(1008, 508), cs, scr); sb.Reset(new Vec(200, 200), cs, scr);
bool together = false;
for (int i = 0; i < 60 * 60 * 20 && !together; i++)
{
    foreach (var g in duo) g.Update(dt, cs, scr, friends: duo);
    together = sa.IsAsleep && sb.IsAsleep && sb.State == PetState.Resting && (sa.Position - sb.Position).Length < 1.2 * 64;
}
Check(together, "a veces se va a dormir junto a otro gato");
// Siguiéndote, no se ponen a jugar entre ellos.
var fa = new PetBrain(70) { Size = 64, Behavior = Behavior.Follow, Slot = 0 };
var fb = new PetBrain(71) { Size = 64, Behavior = Behavior.Follow, Slot = 1 };
var fl = new List<PetBrain> { fa, fb };
fa.Reset(new Vec(500, 500), cs, scr); fb.Reset(new Vec(600, 500), cs, scr);
bool followersPlayed = false;
for (int i = 0; i < 60 * 60 * 10; i++) { foreach (var g in fl) g.Update(dt, cs, scr, friends: fl); if (fa.State is PetState.PlayChase or PetState.PlayFlee) followersPlayed = true; }
Check(!followersPlayed, "mientras te siguen no se ponen a jugar entre ellos");

Console.WriteLine(fails == 0 ? "\nTODO OK" : $"\n{fails} FALLOS");
return fails;
