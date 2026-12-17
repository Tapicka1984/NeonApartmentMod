# Neon Apartment Mod

A mod for **Third Crisis: Neon Nights** that gives Zoey her own place: apartment 4B in Halcyon Tower.

## What it adds

- An optional side mission, "A Place of My Own". It starts when Zoey walks past a guy on the phone in the Residential District.
- Halcyon Tower, with a broken blue sign and a door you can use. The apartment costs 17.000.
- A furnished apartment: living room with a kitchen, main bedroom, office, gaming room, two bathrooms and three guest rooms.
- A bed (sleep until morning and save) and two working showers.

The fridge, TVs and wardrobe are only decoration for now.

## Install

You need the game on Windows, [BepInEx 5 (x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) and [Python 3](https://www.python.org/downloads/).

1. Unzip BepInEx into the game folder, so that `winhttp.dll` is next to the game's `.exe`.
2. Start the game once and close it.
3. Open `BepInEx/config/BepInEx.cfg` and set `HideManagerGameObject = true`.
4. Download this repository (Code > Download ZIP) and copy its `BepInEx` folder into the game folder.
5. Run `BepInEx/plugins/NeonApartmentMod/get_sprites.bat`. It should end with `152/152 sprites` and `Done`.
6. Start the game and go to the Residential District.

Step 5 is needed because the apartment is furnished with the game's own sprites. They are not included here. The script copies them from your installed game.

If the script can't find the game, pass the path to it:

```
python get_sprites.py "D:\SteamLibrary\steamapps\common\Third Crisis Neon Nights"
```

## Saves

The mod keeps its progress in `BepInEx/plugins/NeonApartmentMod/saves`, one file for each game save. It doesn't add its own data to your game saves. Money you pay and time you sleep are normal game changes and are saved by the game.

To uninstall, leave the apartment, save the game outside and delete the `NeonApartmentMod` folder.

## Controls in the apartment

| Keys | Action |
|---|---|
| Ctrl + numpad + / - | Room brightness |
| Ctrl + Shift + numpad + / - | Lamp brightness |
| Mouse wheel | Zoom |

## Settings

The config file is `BepInEx/config/cz.tappy.neonapartment.cfg`. It appears after the first start with the mod. You can change the price, positions, brightness and zoom there.

Set `EnableDebugKeys = true` to turn on the test keys:

| Keys | Action |
|---|---|
| Ctrl + F3 | Write the current position to the log |
| Ctrl + Shift + F3 | Move the building entrance here |
| Ctrl + F4 | Play the phone call here |
| Ctrl + Shift + F4 | Move the guy on the phone here |
| Ctrl + F5 | Use the Halcyon Tower door |
| Ctrl + F8 | Sleep |
| Ctrl + F9 | Shower |
| Ctrl + F10 | Reload the config and go to the entrance |
| Ctrl + F11 | Reset the quest in the current save |

## Problems

The log is in `BepInEx/plugins/NeonApartmentMod/NeonApartmentMod.log`. Please attach it when you open an issue.

## Build

You need the .NET SDK and the game with BepInEx installed.

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Third Crisis Neon Nights"
```

---

Unofficial fan mod, not connected to the developers of the game.
