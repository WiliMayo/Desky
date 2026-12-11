namespace Desky.Pet;

/// <summary>
/// Las frases de los bocadillos, agrupadas por situación. Todas son variantes de "miau" o "meow":
/// el tono (sorpresa, sueño, protesta) se nota en las mayúsculas, las letras alargadas y los signos.
/// </summary>
public static class Speech
{
    public static readonly string[] Chatter = ["¡Miau!", "Miau~", "Meow", "miau miau", "Meeeow~", "Miiiau"];
    public static readonly string[] Curious = ["¿Miau?", "¿Meow?", "¿Miiiau?", "¿¿Meeow??"];
    public static readonly string[] Caught = ["¡MEOW!", "¡MIAAAU!", "¡Miau, miau, miau!"];
    public static readonly string[] Sleepy = ["miau…", "meeow…", "miiiaaau…"];
    public static readonly string[] Dragged = ["¡Miaaaaaaauuuu!", "¡MEEEEOW!", "¡¿MIAU?!"];
    public static readonly string[] Paused = ["Miau.", "Meow."];
    public static readonly string[] Resumed = ["¡Miau miau!", "¡Meow meow!"];
    public static readonly string[] GoodNight = ["Miaaauuu…", "Meeeoooow…", "miau… miau…"];
    public static readonly string[] GoodMorning = ["¡Miaaau!", "¡Meeeow!", "¡MIAU MIAU!"];
    public static readonly string[] Hello = ["¡Miau! ¡Miau!", "¡Meow~!", "¡Miiiaaau~!"];
    public static readonly string[] Zoomies = ["¡¡MIAAAU!!", "¡MEOW MEOW MEOW!", "¡Miau-miau-miau!"];
    public static readonly string[] Play = ["¡Miau!", "¡Meow~!", "¡Mia-miau!"];
    public static readonly string[] Caught2 = ["¡Miaaau!", "¡MEOW!"];
    public static readonly string[] Friend = ["Miau~", "Meow~", "¿Miau?"];
    public static readonly string[] WelcomeBack = ["¡Miau! ¡Miau!", "¡Meeeow!", "¡Miiiau~!"];
    public static readonly string[] LeaveMeAlone = ["mmmiau…", "mmmeow…"];

    public static string Pick(string[] options, Random rng) => options[rng.Next(options.Length)];
}
