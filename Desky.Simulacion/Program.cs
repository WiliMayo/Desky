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
Vec Target(Vec c) => new(c.X + 8, c.Y + 8);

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
Check(b.State == PetState.Resting && (b.Position - Target(c1)).Length < 1, "llega junto al cursor y descansa");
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
Check((b.Position - Target(new Vec(100, 100))).Length < 1, "y llega al cursor");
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
Check(b.State == PetState.Resting && (b.Position - Target(cm)).Length < 1, $"cruza al segundo monitor ({b.Position})");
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
Check(b.State == PetState.Resting && (b.Position - Target(cg)).Length < 1, $"monitores desalineados: rodea el hueco y llega ({b.State}, {b.Position})");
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
bedtime = false; speeches.Clear();
Run(new Vec(100, 100), 0.1);
Check(b.State == PetState.Resting && speeches.Any(s => Speech.GoodMorning.Contains(s)), "al terminar el horario se despierta");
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
for (int i = 0; i < 60 * 15; i++) foreach (var p in pets) p.Update(dt, cp, scr);
var rects = pets.Select(p => new Area(p.Position.X, p.Position.Y, p.Position.X + 64, p.Position.Y + 64)).ToList();
Check(rects.All(r => !r.Contains(cp)), "ninguna tapa el cursor");
bool overlap = false; for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (Math.Abs(rects[i].Left - rects[j].Left) < 64 && Math.Abs(rects[i].Top - rects[j].Top) < 64) overlap = true;
Check(!overlap, $"se sientan alrededor del cursor sin amontonarse: {string.Join(" ", pets.Select(p => p.Position))}");
b = new PetBrain(20) { Size = 64, Behavior = Behavior.Natural }; b.Reset(new Vec(500, 500), new Vec(500, 500), scr);
speeches.Clear(); Run(new Vec(500, 500), 600);
Check(speeches.Count >= 5, $"habla de vez en cuando ({speeches.Count} bocadillos en 10 min: {string.Join(" | ", speeches.Take(6))}…)");

Console.WriteLine(fails == 0 ? "\nTODO OK" : $"\n{fails} FALLOS");
return fails;
