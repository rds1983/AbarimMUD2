# AbarimMUD

Action RPG MUD engine written in C# on .NET 10, with all game data stored as JSON.

## Layout

| Path | Contents |
| --- | --- |
| `Data/` | Game data (areas, mobiles, items, player data, configuration, etc.) in JSON |
| `AbarimMUD/` | Engine source code and `AbarimMUD.csproj` |
| `AbarimMUD.Tests/` | xUnit unit tests |
| `AbarimMUD.Export/` | Console tool that exports area maps to PNG |
| `Documentation/` | Player and Admin documentation |

## Requirements

- .NET 10 SDK

## Build and test

```sh
dotnet build AbarimMUD.slnx
dotnet test AbarimMUD.slnx
```

CI (`.github/workflows/ci.yml`) builds the solution and runs the tests on every push
and pull request to `master`.

## Documentation

- Player guide: `Documentation/Player/`
- Administration and developer guide: `Documentation/Admin/`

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
[export guide](Documentation/Admin/Export.md) for details.

## Code metrics

C# source in `AbarimMUD/`, `AbarimMUD.Tests/` and `AbarimMUD.Export/`, excluding
`bin/` and `obj/`. Lines are split into blank, comment and code; "Code" is the
non-blank, non-comment total.

| Project | Files | Lines | Blank | Comment | Code | Size |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `AbarimMUD` (engine) | 128 | 10,002 | 1,736 | 1,330 | 6,936 | 289.1 KiB |
| `AbarimMUD.Tests` | 44 | 6,926 | 1,149 | 59 | 5,718 | 174.9 KiB |
| `AbarimMUD.Export` | 3 | 395 | 66 | 31 | 298 | 11.5 KiB |
| **Total** | **175** | **17,323** | **2,951** | **1,420** | **12,952** | **475.5 KiB** |

## License

MIT — see [LICENSE](LICENSE).
