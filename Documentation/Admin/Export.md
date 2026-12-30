# Map Export

`AbarimMUD.Export` is a console utility that renders a PNG map for every area and writes a
Markdown table of every mobile's XP award.

## Usage

```sh
dotnet run --project AbarimMUD.Export -- <data-directory> <output-directory>
```

Both arguments are required:

| Argument | Meaning |
| --- | --- |
| `data-directory` | Folder containing `areas/*.json` (the same data folder the engine uses) |
| `output-directory` | Folder where generated files are written |

For each area a PNG is written to:

```
<output-directory>/maps/<area-name>.png
```

The file name is the area's `name` with any characters invalid for file names replaced
by `_`.

Next to each PNG the exporter keeps a small cache file:

```
<output-directory>/maps/<area-name>.json
  { "lastAccess": "<timestamp of the area file>" }
```

The cache records when the area file was last written. On each run, a map is
**regenerated only when** its cache file is missing, or the area file's modification
time is later than the timestamp stored in the cache. Otherwise the existing PNG is
kept and the run is fast. Editing an area's JSON therefore rebuilds just that map.

The exporter also writes a Markdown table of all mobiles and their effective XP awards,
sorted from lowest XP to highest:

```
<output-directory>/mobiles.md
```

Each row shows the mobile id, short name, level, hit points, armor class, damage reduction,
attacks (damage, attack bonus and count), and XP as the last column. `Experience` values left
unset (`null` or omitted) in mobile data use the auto-calculated award, matching the game.

Example:

```sh
dotnet run --project AbarimMUD.Export -- Data map-output
# -> map-output/maps/Freeport.png
# -> map-output/mobiles.md
```

## How it works

1. `WorldLoader` loads and validates every area, exactly as the engine does.
2. `AreaMapConverter` maps each area to a MUDMapBuilder `MMBArea`: rooms become
   `MMBRoom`s and exits become directional connections (`north`, `east`, `south`,
   `west`, `up`, `down`).
3. `MUDMapBuilder.MapBuilder.MultiRun` lays the rooms out on a grid (fixing obstacles
   and intersections), then `MMBArea.BuildPng` renders the image.
4. If a layout cannot be produced (`ResultType` other than `Success`), that area is
   skipped and a message is logged; other areas are still exported.

## Highlighted rooms

The exporter colors rooms so important places stand out:

| Room | Highlight |
| --- | --- |
| Spawn room (`startingRoomId` from `settings.json`) | Green frame |
| Rooms with `"isSpecial": true` | Gold text |
| Mobile spawns | Listed inside the room in dark red, by short name |
| Exits into another area | A blue placeholder box labelled `To <area> #<roomId>` |

When a room's exit points at a room in a different area, the exporter draws a blue
stand-in room with the name `To <area> #<roomId>` (for example `To Eldwood #122`) and
connects it, instead of leaving a dangling exit to a room not on this map. Repeated
exits to the same foreign room share one placeholder.

The exporter loads settings the same way as the engine: `settings.json`, with
`settings.local.json` (if present) overriding the settings it defines.
`isSpecial` is a per-room flag in the area JSON; mark guilds, shops, taverns and other
points of interest with it. See the [game data reference](GameData.md#room).

Invalid game data (for example a broken area file) aborts the run with a
`GameDataException` message and a non-zero exit code. A missing or malformed argument
list prints a usage line and exits with code 1.

## Dependencies

Layout and rendering are provided by the [MUDMapBuilder](https://www.nuget.org/packages/MUDMapBuilder)
NuGet package, which uses SkiaSharp for image output.
