# AbarimMUD

Action RPG MUD engine written in C# on .NET 10, with all game data stored as JSON.

## Layout

| Path | Contents |
| --- | --- |
| `Data/` | Game data (areas, mobiles, items, player data, configuration, etc.) in JSON |
| `AbarimMUD/` | Engine source code and `AbarimMUD.csproj` |
| `AbarimMUD.Tests/` | xUnit unit tests |
| `AbarimMUD.Export/` | Console tool that exports area maps to PNG |
| `Documentation/` | Player, Admin and Developer documentation |

## Requirements

- .NET 10 SDK

## Build and test

```sh
dotnet build AbarimMUD.slnx
dotnet test AbarimMUD.slnx
```

## Documentation

- Player guide: `Documentation/Player/`
- Administration guide: `Documentation/Admin/`
- Developer guide: `Documentation/Developer/`

## Running

```sh
dotnet run --project AbarimMUD -- Data
```

The first argument is the path to the data directory (for example `Data`).
A local `AbarimMUD/Properties/launchSettings.json` (git-ignored) can point at your
own data folder for IDE and `dotnet run` launches.

The engine runs a telnet server on the port configured in `Data/Settings.json`
(default 4000). Connect with any telnet client:

```sh
telnet localhost 4000
```

Register an account, then create a player and move around with the direction commands
(`north`, `south`, `east`, `west`, `up`, `down`). See the player guide for details.

## Exporting area maps

`AbarimMUD.Export` renders a PNG map for every area using MUDMapBuilder:

```sh
dotnet run --project AbarimMUD.Export -- Data map-output
```

The first argument is the data directory, the second the output directory. Maps are
written to `map-output/maps/<area-name>.png`. See the
[export guide](Documentation/Developer/Export.md) for details.

## Code metrics

C# source in `AbarimMUD/`, `AbarimMUD.Tests/` and `AbarimMUD.Export/`, excluding
`bin/` and `obj/`. Lines are split into blank, comment and code; "Code" is the
non-blank, non-comment total.

| Project | Files | Lines | Blank | Comment | Code | Size |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `AbarimMUD` (engine) | 71 | 4,462 | 800 | 466 | 3,196 | 122.4 KiB |
| `AbarimMUD.Tests` | 32 | 5,387 | 938 | 47 | 4,402 | 139.9 KiB |
| `AbarimMUD.Export` | 3 | 368 | 61 | 30 | 277 | 10.8 KiB |
| **Total** | **106** | **10,217** | **1,799** | **543** | **7,875** | **273.1 KiB** |

## License

MIT — see [LICENSE](LICENSE).
