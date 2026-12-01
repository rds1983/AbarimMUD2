# Map Export

`AbarimMUD.Export` is a console utility that renders a PNG map for every area.

## Usage

```sh
dotnet run --project AbarimMUD.Export -- <data-directory> <output-directory>
```

Both arguments are required:

| Argument | Meaning |
| --- | --- |
| `data-directory` | Folder containing `Areas/*.json` (the same data folder the engine uses) |
| `output-directory` | Folder where generated files are written |

For each area a PNG is written to:

```
<output-directory>/maps/<area-name>.png
```

The file name is the area's `name` with any characters invalid for file names replaced
by `_`.

Example:

```sh
dotnet run --project AbarimMUD.Export -- Data map-output
# -> map-output/maps/Freeport.png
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
| Spawn room (`startingRoomId` from `Settings.json`) | Green frame |
| Rooms with `"isSpecial": true` | Gold text |
| Mobile spawns | Listed inside the room in dark red, by short name |

The spawn room uses `Settings.local.json` if present, matching the engine's behavior.
`isSpecial` is a per-room flag in the area JSON; mark guilds, shops, taverns and other
points of interest with it. See the [game data reference](GameData.md#room).

Invalid game data (for example a broken area file) aborts the run with a
`GameDataException` message and a non-zero exit code. A missing or malformed argument
list prints a usage line and exits with code 1.

## Dependencies

Layout and rendering are provided by the [MUDMapBuilder](https://www.nuget.org/packages/MUDMapBuilder)
NuGet package, which uses SkiaSharp for image output.
