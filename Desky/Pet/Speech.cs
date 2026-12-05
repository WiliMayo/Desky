namespace Desky.Pet;

/// <summary>Las frases de los bocadillos, agrupadas por situación.</summary>
public static class Speech
{
    public static readonly string[] Chatter = ["¡Miau!", "Miau~", "Meow", "Nya~", "Mrrr…", "*ronronea*", "Prrr~"];
    public static readonly string[] Curious = ["¿Miau?", "¿Mrr?", "¿Eh?", "¿Jugamos?"];
    public static readonly string[] Caught = ["¡Te atrapé!", "¡Miau!", "¡Ja!"];
    public static readonly string[] Sleepy = ["Zzz…", "Zzz… zzz…", "*bosteza*"];
    public static readonly string[] Dragged = ["¡Bájame!", "¡Miaaau!", "¡Eh!", "¡Uy!"];
    public static readonly string[] Paused = ["¿Miau?", "Vale, me quedo aquí", "*se sienta*"];
    public static readonly string[] Resumed = ["¡Miau!", "¡Allá voy!", "¡Nya!"];
    public static readonly string[] GoodNight = ["Buenas noches…", "Hora de dormir", "*bosteza*"];
    public static readonly string[] GoodMorning = ["¡Buenos días!", "¡Miau! Ya desperté", "*se estira*"];
    public static readonly string[] Hello = ["¡Hola!", "¡Miau! ¡Hola!", "¡Nya! ¿Qué tal?"];
    public static readonly string[] LeaveMeAlone = ["Zzz… déjame dormir", "Mmm… cinco minutos más"];

    public static string Pick(string[] options, Random rng) => options[rng.Next(options.Length)];
}
