# Hall Pass

A mod menu for **Kindergarten** and **Kindergarten 2**. One download, works in both games. Single-player only, because that's all these games are.

![The Hall Pass menu](images/menu.png)

## Install

1. Download the zip: **[HallPass.zip](https://github.com/bbau8835/hall-pass-kindergarten/raw/main/download/HallPass.zip)**
2. Right-click the zip and pick **Extract All**. Close the game if it's open.
3. Copy everything you extracted into the game's folder, next to its `.exe`:
   - `steamapps\common\Kindergarten`
   - `steamapps\common\Kindergarten 2`
4. Start the game. A yellow note says "Hall Pass is on". Press **F6**.

Want it in both games? Copy the files into both folders. The first start takes a bit longer than usual.

> Made for **v2.05** on **Steam for Windows**. A game update could break it, and there's no promise of a fix.

## Keys

| Key | What it does |
|---|---|
| F6 | Open or close the menu |
| F1 / F2 / F3 | +$1 / +$5 / +$10 |
| F4 | Unlimited apples |
| F5 | Walk speed: normal, fast, very fast, zoomies |
| F7 | Noclip |
| F8 | Unstick me |
| F9 | Can't die |
| Tab | Hold to fast-forward |

## What's in the menu

- **Cheats:** money, apples, walk speed, can't die, noclip, game speed, instant text, block achievements
- **Items:** click any item to get it, right-click to drop it
- **Places:** change the time of day or go to a room
- **Unlocks:** unlock everything on a save file, with a backup made first
- **Kindergarten only:** Buggs won't rob you
- **Kindergarten 2 only:** win a card battle, endless mana, can't lose hearts

## Good to know

- With unlimited apples on, talking and buying are free, but pressing Enter still eats one. Some scenes wait for time to pass, so eat one if nothing is happening.
- "Can't die" gets you back up, but the story may have nothing left to do there. Use Places to move on.
- Save backups are in `BepInEx\config\HallPassBackups`.
- Unlimited apples, noclip and game speed turn off when you close the game.
- If you want to earn achievements for real later, turn on "Block achievements" first.

## Remove it

Delete `winhttp.dll` from the game's folder. To remove everything, also delete the `BepInEx` folder, `doorstop_config.ini` and `.doorstop_version`.

## Something broke?

Open an issue. Say which game it was and what you pressed, and attach `BepInEx\LogOutput.log` from the game's folder.

## Is it safe?

All of the mod's code is in [`src`](src), so you can read it or build it yourself. It doesn't connect to the internet. The other files in the zip are [BepInEx 5.4.23.5](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5), the mod loader, unmodified. No game files are included.

## Build it

You need the .NET SDK and a game folder with BepInEx 5 in it.

```
cd src
dotnet build -c Release -p:Game="C:\Program Files (x86)\Steam\steamapps\common\Kindergarten 2"
```

The same `HallPass.dll` goes in `BepInEx\plugins\HallPass` in both games.

---

Made by [bbau8835](https://github.com/bbau8835) and [Claude](https://github.com/claude).

A fan-made mod, not connected to the makers of Kindergarten. BepInEx and the libraries that come with it belong to their authors; their licenses are in [`licenses`](licenses).
