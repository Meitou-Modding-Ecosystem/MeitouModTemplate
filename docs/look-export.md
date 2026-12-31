# A dressed race for Blendshi

`tools\Export-Look.ps1` writes how Meitou dresses a race with chosen items as a look file (`look.json`), and
[Blendshi](https://github.com/Meitou-Modding-Ecosystem/Blendshi)'s **Import from Kenshi** puts it on its rig: worn items bend with the skeleton,
weapons sit on their bones, all with the game's textures. Use it to make an animation that has to work with real armour, or to check a new
piece against what it is worn with.

The tool (`tools/LookExport`) loads the game the way a session does: the base game, then the mods, each code mod's data phase run in load order.
So items a code mod makes while the game loads (Chocolate Robotics Expansion's power armour) are there too. It then asks Meitou's
`CharacterAppearance` what it draws and where.

## Before you start

- Kenshi installed, found through `KENSHI_PATH`, `meitou.local.json` or Steam (`-Kenshi` sets it).
- The .NET SDK this repo builds with (`global.json`).
- The mods you want installed in Kenshi's mods folder or the Workshop.

## Make a look

```powershell
powershell -ExecutionPolicy Bypass -File tools\Export-Look.ps1 -Race Greenlander -Sex male -Item "Holy Redeemer Cuirass","Holy Redeemer Helm","Katana" -Mods chocolate.robotics -Out look.json
```

It prints one line naming the file, the race and the number of parts. Then, in Blender, Kenshi tab: **Import from Kenshi** and pick the file.

| Option | Default | Meaning |
| --- | --- | --- |
| `-Race` | | the RACE (or CHARACTER) record, by name or string id |
| `-Sex` | `male` | `male` or `female` |
| `-Item` | none | items worn and carried, by name or string id; the first weapon is held in hand |
| `-Sheathed` | | weapons stay in their sheaths and on the back |
| `-Mods` | the game's `mods.cfg` | the mods to load, by folder name or code mod id, in load order |
| `-NoMods` | | the base game only |
| `-Kenshi` | found | the Kenshi folder |
| `-DryRun` | | print the command line and run nothing |

An item or race that isn't found stops it with the name. A code mod built for an engine the tool's doesn't load is refused, as the game would
refuse it, and its records are then missing: rebuild against this repo's engine.

## look.json

Format `blendshi-look`, version 1. Paths are absolute on the machine that wrote it; files are found the way the game finds them (the last mod
loaded wins). Positions and turns are in the game's units and axes (y up), relative to the bone. A field that can't be filled is null.

| Field | Meaning |
| --- | --- |
| `meitou`, `kenshi`, `mods` | the engine version, the Kenshi folder, the mods loaded in order |
| `race` | `id`, `name`, `sex`, and `skeleton`: the .skeleton the body is skinned to |
| `partMap`, `hiddenParts` | the race's part map for this sex, and the OR of the worn armour's `hide parts` |
| `parts` | every mesh drawn, below |
| `hiddenRegions` | the body regions the shown items' `hide body` names |

Each part:

| Field | Meaning |
| --- | --- |
| `kind` | `body` (the race's body, hair, beard), `skinned` (worn on the skeleton) or `attached` (on a bone at an offset) |
| `item`, `itemId`, `slot` | the item's name and string id (null for body parts), the engine's slot name in lower case |
| `mesh`, `submeshes` | the .mesh drawn for this race and sex; `submeshes` null means all |
| `textures` | `diffuse`, `normal`, `metal`; the body part also `headDiffuse` and `headNormal` (the head sits at v -1..0) |
| `tint` | the dye's first colour, 0..1, or null |
| `bone`, `point` | an attached part's bone and attachment point (`hands`, `hip`, `back`, `back2`) |
| `position`, `rotation`, `scale` | an attached part's offset from its bone: `[x, y, z]`, `[w, x, y, z]`, `[x, y, z]` |
| `hideParts`, `hideBody` | the item's `hide parts` and the regions its `hide body` names |

An attached part sits where Meitou's renderer puts it: the point's turn, then its position plus the item's own offset, after the item's own
placement (`hands` is `Bip01 Prop2` with no offset; `hip`, `back` and `back2` come from the race's attachment points file). A part Meitou holds
at a binding-pose placement (a carried lantern's meshes) is left out, with a line on the error output.
