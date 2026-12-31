# Moss On Slabs

A small Vintage Story mod that lets moss lie directly on the half blocks of Terrain Slabs.

## The problem

The game draws moss as a flat layer at the height of a full block. The mod Place On Slabs also tells the game that the top of a half block is solid, so the game does not look at the block's real shape. The moss then floats half a block above it.

## The fix

Shortly before the game draws a thin layer such as moss, this mod checks the block below it. If that is a half block, the layer is lowered by the missing height. No blocks and no saved data are changed, so the mod can be removed at any time. The moss then floats again.

If a new game version draws moss differently, the mod writes a warning to the client log and does nothing.

## Who needs it

- **Without Wildwood:** only you. The mod changes what you see, so you can use it alone on a server that has Terrain Slabs.
- **With Wildwood:** the server and all players. Wildwood only puts moss on half blocks if the server has this mod. Land that already exists does not get the missing moss later.

If the server has the mod, every player needs it to join.

Since version 0.1.2, the game should keep the mod active on a server that does not have it. I have only checked this in the game's code. I have not tried to join such a server yet.

## Checking the download

**SHA-256 of `mossonslabs-0.1.1.zip`:**

```
e2b0e10368a5592ac4d49c4186e319e81830be940c6c951310eca198cf638ed4
```

To check that your file is the original, compare this with the output of `sha256sum mossonslabs-0.1.1.zip` on Linux, or `Get-FileHash mossonslabs-0.1.1.zip` in Windows PowerShell. Upper and lower case don't matter.

## Reporting a problem

Open an issue in this repository, or write a comment on the page of the mod. Tell me what happened and what you expected. The rest helps me to find it, so add what you can:

- **A screenshot.** This mod only changes how moss is drawn, so a picture often says the most.
- **Versions:** of the game and of Moss On Slabs.
- **Other mods:** the list is in `server-main.log`, after "Mods, sorted by dependency". The versions of Terrain Slabs and Place On Slabs help most.
- **The blocks:** which half block it is, and what lies on it.
- **Logs:** `client-main.log`, and for a missing mod or a crash also `server-main.log`. Both are in the `Logs` folder of the game's data folder. The game starts new logs each time, so copy them before you start it again. Logs can contain player names and the address of a server. Remove what you don't want to share.
- **Position, world seed and world settings,** if it only happens in one place. The game shows the position in its coordinate overlay (`Ctrl+V` by default, or "Coordinate overlay" in the settings). The seed is in `server-main.log`, after "Using world seed".

## Build

`VINTAGE_STORY` must be the folder of the game, the one with `VintagestoryAPI.dll`.

```
VINTAGE_STORY=/path/to/game dotnet build mod -c Release
zip -j mossonslabs-0.1.2.zip mod/modinfo.json mod/bin/Release/MossOnSlabs.dll LICENSE
```

## Testing

The mod has been tested in the game and currently shows no warnings.

The automated tests of Wildwood also start a real server with this mod. For that I use [Atlas](https://github.com/Pixnop/Atlas), a test framework that has nothing to do with the mod Atlas Worlds. Atlas can't test what the game draws, so I check the moss itself in the game.

## Licence

Copyright (C) 2026 maneater_buddha

Moss On Slabs is free software under the GNU Affero General Public License, version 3. The full text is in [LICENSE](LICENSE).

You may use, change and share it. If you share a **changed version**, or run one on a server for others, you must offer them its source code under the same licence.
