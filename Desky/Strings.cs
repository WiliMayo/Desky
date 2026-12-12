using Desky.Pet;

namespace Desky;

public enum Language { English, Spanish }

/// <summary>
/// Textos de la interfaz en cada idioma. Desky es macho: en español, todo lo que se refiere
/// a él va en masculino ("quieto", "este gato").
/// </summary>
public sealed class Strings
{
    /// <summary>Los textos del idioma elegido en Ajustes.</summary>
    public static Strings Current => current ?? English;   // (English se crea más abajo)
    static Strings? current;

    public static Strings For(Language language) => language == Language.Spanish ? Spanish : English;

    public static void Use(Language language) => current = For(language);

    /// <summary>Idiomas en el orden del selector, cada uno escrito en su propio idioma.</summary>
    public static readonly (Language Language, string Name)[] Languages =
        [(Language.English, "English"), (Language.Spanish, "Español")];

    // ---- Menú ----
    public required string Stay { get; init; }
    public required string Follow { get; init; }
    public required string Skin { get; init; }
    public required string OpenSkinsFolder { get; init; }
    public required string RemovePet { get; init; }
    public required string PauseAll { get; init; }
    public required string ResumeAll { get; init; }
    public required string AddPet { get; init; }
    public required string Behavior { get; init; }
    public required string Size { get; init; }
    public required string Speed { get; init; }
    public required string AlwaysOnTop { get; init; }
    public required string Bubbles { get; init; }
    public required string StartWithWindows { get; init; }
    public required string SettingsMenu { get; init; }
    public required string Hide { get; init; }
    public required string Show { get; init; }
    public required string Exit { get; init; }

    public required string[] BehaviorNames { get; init; }   // Natural, Follow, Wander
    public required string[] SizeNames { get; init; }       // escalas 1 a 4
    public required string[] SpeedNames { get; init; }      // lento, normal, rápido
    public required string[] CornerNames { get; init; }     // en el orden de Corner
    public required Dictionary<string, string> SkinNames { get; init; }

    // ---- Ventana de ajustes ----
    public required string SettingsTitle { get; init; }
    public required string General { get; init; }
    public required string LanguageLabel { get; init; }
    public required string AlwaysOnTopLong { get; init; }
    public required string BubblesLong { get; init; }
    public required string HideInFullscreen { get; init; }
    public required string SleepSection { get; init; }
    public required string SleepEnabled { get; init; }
    public required string SleepFrom { get; init; }
    public required string SleepUntil { get; init; }
    public required string SleepFromTip { get; init; }
    public required string SleepUntilTip { get; init; }
    public required string Corner { get; init; }
    public required string SettingsTab { get; init; }
    public required string CatsTab { get; init; }
    public required string CatsHelp { get; init; }
    public required string CatName { get; init; }
    public required string CatsCount { get; init; }   // {0} = gatos, {1} = máximo
    public required string SkinsSection { get; init; }
    public required string SkinsHelp { get; init; }
    public required string Ok { get; init; }
    public required string Cancel { get; init; }

    // ---- Avisos ----
    public required string BadTime { get; init; }
    public required string SameTime { get; init; }
    public required string StartupFailed { get; init; }       // {0} = motivo
    public required string SkinsFolderFailed { get; init; }   // {0} = motivo
    public required string SaveFailed { get; init; }          // {0} = carpeta, {1} = motivo
    public required string UnexpectedError { get; init; }     // {0} = motivo, {1} = archivo de registro
    public required string SkinsReadmeFile { get; init; }
    public required string SkinsReadme { get; init; }

    public string BehaviorName(Pet.Behavior behavior) => BehaviorNames[(int)behavior];
    public string CornerName(Pet.Corner corner) => CornerNames[(int)corner];

    /// <summary>Nombre visible de una piel: las de serie se traducen; las propias, tal cual.</summary>
    public string SkinName(string skin) => SkinNames.TryGetValue(skin, out var name) ? name : skin;

    public static readonly Strings English = new()
    {
        Stay = "Stay still",
        Follow = "Follow",
        Skin = "Skin",
        OpenSkinsFolder = "Open custom skins folder…",
        RemovePet = "Remove this cat",
        PauseAll = "Pause all",
        ResumeAll = "Resume all",
        AddPet = "Add a cat",
        Behavior = "Behavior",
        Size = "Size",
        Speed = "Speed",
        AlwaysOnTop = "Always on top",
        Bubbles = "Speech bubbles",
        StartWithWindows = "Start with Windows",
        SettingsMenu = "Settings…",
        Hide = "Hide",
        Show = "Show",
        Exit = "Close Desky",

        BehaviorNames =
        [
            "Natural (sometimes follows you, sometimes wanders)",
            "Always follow the cursor",
            "Wander around the screen",
        ],
        SizeNames = ["Small", "Normal", "Large", "Huge"],
        SpeedNames = ["Slow", "Normal", "Fast"],
        CornerNames = ["Bottom right", "Bottom left", "Top right", "Top left"],
        SkinNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Naranja"] = "Orange", ["Gris"] = "Gray", ["Negro"] = "Black",
            ["Blanco"] = "White", ["Crema"] = "Cream", ["Azul"] = "Blue",
            ["Gris azulado"] = "Blue gray", ["Chocolate"] = "Chocolate", ["Canela"] = "Cinnamon",
            ["Beige grisáceo"] = "Grayish beige", ["Atigrado marrón"] = "Brown tabby", ["Plateado"] = "Silver",
        },

        SettingsTitle = "Desky Settings",
        General = "General",
        LanguageLabel = "Language",
        AlwaysOnTopLong = "Always on top of other windows",
        BubblesLong = "Show speech bubbles (Meow!, Miau!…)",
        HideInFullscreen = "Hide while a game or video is full screen",
        SleepSection = "Sleep schedule",
        SleepEnabled = "Go to sleep in a corner during these hours",
        SleepFrom = "From",
        SleepUntil = "until",
        SleepFromTip = "Bedtime (HH:mm)",
        SleepUntilTip = "Wake-up time (HH:mm)",
        Corner = "Corner",
        SettingsTab = "Settings",
        CatsTab = "Cats",
        CatsHelp = "Add or remove cats and give each one a name. Changes are applied when you press OK.",
        CatName = "Name",
        CatsCount = "{0} of {1}",
        SkinsSection = "Skins",
        SkinsHelp = "Right-click a cat → Skin to change its skin. You can also make your own skins from your PNG files.",
        Ok = "OK",
        Cancel = "Cancel",

        BadTime = "Write the sleep hours as HH:mm, for example 23:00 and 07:30.",
        SameTime = "Bedtime and wake-up time can't be the same.",
        StartupFailed = "Couldn't change Start with Windows: {0}",
        SkinsFolderFailed = "Couldn't open the skins folder:\n{0}",
        SaveFailed = "Desky can't save its settings in its own folder:\n{0}\n\n{1}\n\n" +
                     "Desky will keep working, but your changes won't be remembered. " +
                     "Move the Desky folder somewhere you can write to (for example, Documents).",
        UnexpectedError = "Desky ran into an error but is still running:\n\n{0}\n\nDetails are in {1}",
        SkinsReadmeFile = "ReadMe.txt",
        SkinsReadme =
            """
            Desky custom skins
            ==================

            Create one folder per skin here (its name is what you'll see in the menu)
            and put 32x32 PNG files inside, named like the original sprites:
            Eko_stand.png, MovDer1.png, Neko_dormido1.png, etc.

            Any sprite you leave out is taken from the original orange cat.
            To see a new skin, open Desky's menu again.
            """,
    };

    public static readonly Strings Spanish = new()
    {
        Stay = "Quedarse quieto",
        Follow = "Seguir",
        Skin = "Piel",
        OpenSkinsFolder = "Abrir carpeta de pieles propias…",
        RemovePet = "Quitar este gato",
        PauseAll = "Pausar todos",
        ResumeAll = "Reanudar todos",
        AddPet = "Añadir un gato",
        Behavior = "Comportamiento",
        Size = "Tamaño",
        Speed = "Velocidad",
        AlwaysOnTop = "Siempre encima",
        Bubbles = "Bocadillos",
        StartWithWindows = "Iniciar con Windows",
        SettingsMenu = "Ajustes…",
        Hide = "Ocultar",
        Show = "Mostrar",
        Exit = "Cerrar Desky",

        BehaviorNames =
        [
            "Natural (a ratos te sigue, a ratos pasea)",
            "Seguir siempre el cursor",
            "Pasear por la pantalla",
        ],
        SizeNames = ["Pequeño", "Normal", "Grande", "Enorme"],
        SpeedNames = ["Lento", "Normal", "Rápido"],
        CornerNames = ["Abajo a la derecha", "Abajo a la izquierda", "Arriba a la derecha", "Arriba a la izquierda"],
        SkinNames = new(StringComparer.OrdinalIgnoreCase),   // los nombres internos ya están en español

        SettingsTitle = "Ajustes de Desky",
        General = "General",
        LanguageLabel = "Idioma",
        AlwaysOnTopLong = "Siempre por encima de las demás ventanas",
        BubblesLong = "Mostrar bocadillos (¡Miau!, ¡MEOW!…)",
        HideInFullscreen = "Esconderse con juegos o vídeos a pantalla completa",
        SleepSection = "Horario de sueño",
        SleepEnabled = "Irse a dormir a una esquina en este horario",
        SleepFrom = "Desde las",
        SleepUntil = "hasta las",
        SleepFromTip = "Hora de dormir (HH:mm)",
        SleepUntilTip = "Hora de despertar (HH:mm)",
        Corner = "Esquina",
        SettingsTab = "Ajustes",
        CatsTab = "Gatos",
        CatsHelp = "Añade o quita gatos y ponle un nombre a cada uno. Los cambios se aplican al pulsar Aceptar.",
        CatName = "Nombre",
        CatsCount = "{0} de {1}",
        SkinsSection = "Pieles",
        SkinsHelp = "Cambia la piel de un gato con clic derecho sobre él → Piel. También puedes crear pieles propias con tus PNG.",
        Ok = "Aceptar",
        Cancel = "Cancelar",

        BadTime = "Escribe las horas de sueño como HH:mm, por ejemplo 23:00 y 07:30.",
        SameTime = "La hora de dormir y la de despertar no pueden ser la misma.",
        StartupFailed = "No se pudo cambiar el inicio con Windows: {0}",
        SkinsFolderFailed = "No se pudo abrir la carpeta de pieles:\n{0}",
        SaveFailed = "Desky no puede guardar sus ajustes en su carpeta:\n{0}\n\n{1}\n\n" +
                     "Desky seguirá funcionando, pero no recordará tus cambios. " +
                     "Mueve la carpeta de Desky a un sitio donde se pueda escribir (por ejemplo, Documentos).",
        UnexpectedError = "Desky tuvo un error pero sigue funcionando:\n\n{0}\n\nLos detalles están en {1}",
        SkinsReadmeFile = "Léeme.txt",
        SkinsReadme =
            """
            Pieles propias de Desky
            =======================

            Crea aquí una carpeta por piel (su nombre es el que verás en el menú)
            y pon dentro PNG de 32x32 con los mismos nombres que los sprites
            originales: Eko_stand.png, MovDer1.png, Neko_dormido1.png, etc.

            Los sprites que falten se toman del gato naranja original.
            Para ver la piel nueva, vuelve a abrir el menú de Desky.
            """,
    };
}
