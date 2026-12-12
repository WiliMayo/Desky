# Desky

A desktop pet for Windows: a little pixel-art cat that lives on your screen. He chases your
mouse cursor, wanders around, plays, grooms himself, naps, and says the occasional *meow*.

Desky is based on **Neko98**, the classic Windows desktop cat, and brings it up to date with
multiple cats, skins, a more natural personality, and support for modern multi-monitor setups.

## Download

1. Go to [Releases](../../releases) and download **Desky-*version*-win-x64.zip**.
2. Extract it anywhere you like (for example, in your Documents folder).
3. Run `Desky\Desky.exe`.

There's nothing to install. It runs on Windows 10 and 11 (64-bit). The folder is portable: it
keeps its settings and your custom skins inside, so you can move it or carry it on a USB drive.

> Avoid extracting it inside *Program Files*: Windows doesn't let programs save files there, so
> Desky wouldn't be able to remember your settings (it will warn you if that happens).

## How to use it

| Action | What happens |
|---|---|
| **Left-click** a cat | He stays still / starts following you again |
| **Click and drag** a cat | Pick him up and put him somewhere else |
| **Right-click** a cat | Menu for that cat (skin, remove) plus the general menu |
| **Tray icon** | The general menu; double-click to hide or show the cats |

From the menu you can add more cats (up to 12), pick the behavior, size and speed, and open
**Settings…** for everything else, including the **Cats** tab, where you can add, remove and
name your cats. The first one is called Desky.

## How he behaves

Choose one of three behaviors:

- **Natural** (default): sometimes he follows you, sometimes he gets bored and goes for a walk.
  If you move the mouse quickly near him while he's wandering, he gets curious and comes back.
- **Always follow the cursor**: the classic Neko behavior.
- **Wander around the screen**: he does his own thing.

And whatever the behavior:

- **When he catches the cursor** he sits down somewhere next to it (a different spot each time)
  and does something different every time: licks
  himself, scratches, yawns, looks around… until he falls asleep. If you move the cursor away
  while he's sleeping, sometimes he wakes up to follow you and sometimes he just keeps sleeping.
- **Zoomies**: every now and then he gets a burst of energy and sprints around the screen.
- **Several cats** each pick their own spot around the cursor, so they don't sit on top of each
  other. They play chase, say hello when they meet, and sometimes curl up to sleep next to a cat
  who's already napping.
- **When you're away** (5 minutes without touching the mouse or keyboard) the cats take a nap
  where they are, and greet you when you come back.
- **Full-screen games, videos and presentations**: the cats hide and come back when you're done.
- **Sleep schedule**: at bedtime all cats walk to a corner of the screen and sleep in a row.
- **Speech bubbles**: every kind of meow, from a tiny *mew* to a loud *MEOW!*
- Works with **multiple monitors**, even if each one uses a different Windows scaling.

## Settings

Open them from the menu → **Settings…**

| Setting | What it does |
|---|---|
| **Behavior** | Natural, always follow the cursor, or wander |
| **Speed** | How fast the cats move (slider from 1 to 5; the menu offers Slow, Normal and Fast) |
| **Size** | Small, Normal, Large or Huge (crisp pixel art at every size) |
| **Language** | English or Spanish |
| **Always on top** | Keep the cats above other windows |
| **Speech bubbles** | Show or hide the meows |
| **Hide while a game or video is full screen** | On by default |
| **Start with Windows** | Open Desky automatically when you sign in |
| **Sleep schedule** | From / until what time, and which corner of the screen they sleep in |
| **Cats** (its own tab) | Add cats with the skin you choose, remove them, and give each one a name (shown at the top of his right-click menu) |

Behavior, size, speed, "always on top", speech bubbles and "start with Windows" are also
available straight from the right-click menu.

## Skins

Each cat can have his own skin: right-click him → **Skin**. There are twelve built-in colors:
Orange, Gray, Black, White, Cream, Blue, Blue gray, Chocolate, Cinnamon, Grayish beige, Brown tabby
and Silver.

You can also make your own:

1. Right-click a cat → **Skin** → **Open custom skins folder…** (the `Pieles` folder next to
   `Desky.exe`).
2. Create a folder there with the name of your skin.
3. Put 32×32 PNG images inside, using the same file names as the built-in sprites
   (in [`Desky/Resources`](Desky/Resources), for example `Eko_stand.png` or `MovDer1.png`).
   Any sprite you leave out is taken from the orange cat.

Your skin will show up in the **Skin** menu the next time you open it.

## Where Desky keeps its files

Everything lives in the same folder as `Desky.exe`:

- `settings.json`: your settings, your cats and where they were on the screen
- `Pieles\`: your custom skins
- `error.log`: only created if something unexpected goes wrong

"Start with Windows" is the only thing outside that folder: it adds a `Desky` shortcut to your
Startup folder (type `shell:startup` in the Run dialog, <kbd>Win</kbd>+<kbd>R</kbd>, to see it).
You can also delete that shortcut by hand. If you move the Desky folder, turn the option off and
on again so the shortcut points to the new place.

## Credits

Based on **Neko98**, the classic desktop cat for Windows, and the long line of *Neko* programs
before it.

## License

[MIT](LICENSE).
