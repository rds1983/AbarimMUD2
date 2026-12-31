# AGENTS.md

Instructions for AI agents and contributors working on AbarimMUD.

## Project

AbarimMUD is an Action RPG MUD engine written in C# on .NET 10. All game data —
areas, mobiles, items, player data, configuration, and everything else — is stored as
JSON under `Data/`. Logging uses NLog. Tests use xUnit.

## Technology stack

- C# / .NET 10 (`net10.0`)
- NLog for logging
- xUnit for unit tests
- System.Text.Json (preferred) for JSON serialization

## Repository layout

| Path | Purpose |
| --- | --- |
| `Data/` | JSON game data: areas, mobiles, items, player data, configuration, etc. |
| `Documentation/Player/` | End-user documentation for players |
| `Documentation/Admin/` | Administration and developer documentation |
| `AbarimMUD/` | Engine source code plus `AbarimMUD.csproj` |
| `AbarimMUD.Tests/` | xUnit test project |
| `AbarimMUD.slnx` | Solution file for the whole repository |
| `README.md` | Short overview only |

## Commands

```sh
dotnet build AbarimMUD.slnx      # build everything
dotnet test AbarimMUD.slnx       # run unit tests
dotnet run --project AbarimMUD   # run the engine
```

## Guidelines

- **Keep `README.md` brief.** Substantive documentation belongs in `Documentation/`,
  split by audience (Player, Admin). Do not expand the README into a manual.
- **Game data is JSON, always.** Do not hardcode areas, mobiles, items, player data,
  configuration, or other game content in C#. Read and write it through the JSON data
  layer under `Data/`.
- **New game content goes in `Data/`** as JSON, following the existing file shapes and
  naming conventions in that tree.
- **Do not make grid-like areas unless explicitly asked.** Lay out rooms organically with
  winding paths, irregular branches and dead ends instead of a regular square grid.
- **Every behavior change gets tests.** Add or update xUnit tests in `AbarimMUD.Tests/`.
- **Never add tests that may fail because of randomness.** Seed the random source (or
  inject a fixed `Random`) and assert deterministic outcomes; a test must not pass or fail
  based on dice rolls.
- **Never add tests that require `Data/` to hold specific values.** The shipped game data is
  expected to change; test loaders and behavior with self-contained temporary data instead.
  If you find a test that does either of these, remove it.
- **Never add tests that assert exact user-facing output text.** Do not match rendered
  messages, room descriptions, prompts, menus or logs against literal strings (for example
  "You strap an iron shield to your arm."); assert observable state instead. If you find
  such a test, remove it.
- **Do not recompute expensive values on every access; cache and invalidate.** Derive a
  value on demand and cache it, clearing the cache when its inputs change (as
  `CreatureStats` and `Player.KnownAbilities` do). Never recompute a costly calculation
  eagerly or repeatedly when it could be done lazily.
- **Do not add enums, flags or options unless they are asked for.** Do not invent flags,
  settings or configurable switches to model behavior; put the required logic where it is
  used. Only add one when the user explicitly requests it.
- **Do not check CI.** After pushing, do not poll GitHub Actions or otherwise inspect the CI
  status; if the build fails, the user will say so.
- **Use NLog for logging.** No `Console.WriteLine` debugging left behind.
- **Keep README and docs in sync** with any structural changes. When a change affects
  how the game is run, configured, or administered, update the matching doc under
  `Documentation/` — in particular `Documentation/Admin/` for server and settings
  changes (`Data/settings.json` fields and their behavior).
- **Update the README code metrics** whenever you add, remove or rename C# files, or
  change a source file's size materially. Recompute the table in `README.md` →
  "Code metrics" (files, lines, blank, comment, code, size) from `AbarimMUD/`,
  `AbarimMUD.Tests/` and `AbarimMUD.Export/`, excluding `bin/` and `obj/`, so it stays
  accurate rather than drifting.
- **Follow the existing code style** — nullable reference types enabled, async APIs
  suffixed with `Async`, one public type per file, standard .NET naming conventions.

## Before finishing a task

1. `dotnet build AbarimMUD.slnx` succeeds.
2. `dotnet test AbarimMUD.slnx` passes.
3. Any JSON added under `Data/` is valid and consistent with existing data files.
4. Documentation updated when behavior, data formats, or structure change.
5. README "Code metrics" recomputed if C# files were added, removed, renamed, or
   changed in size.
