# Game Data

All game data is stored as JSON under `Data/`. The engine never hardcodes game content;
it is read from these files at startup.

## Layout

| Path | Contents |
| --- | --- |
| `Data/Areas/*.json` | One file per area, including its rooms |
| `Data/Mobiles/*.json` | One file per mobile (NPC/creature) |
| `Data/Settings.json` | Global game settings |
| `Data/Accounts/<letter>/<account>/account.json` | One account |
| `Data/Accounts/<letter>/<account>/<player>/player.json` | One player |
| `Data/Accounts/<letter>/<account>/<player>/logs/` | Per-player session logs (`<yyyy-MM-dd>.txt`) |

Each `*.json` file in `Data/Areas/` is loaded as a single area. File names are free-form;
use lower `kebab-case` (for example `starting-area.json`).

## Area

```json
{
  "name": "Starting Area",
  "description": "A quiet meadow where new adventurers begin their journey.",
  "roomIdRange": { "from": 1, "to": 100 },
  "repopPeriodMinutes": 15,
  "rooms": [ /* ... */ ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Area name. Required, non-empty. |
| `description` | string | Area description. Required, non-empty. |
| `roomIdRange` | object | Inclusive range of room ids owned by the area (`from`, `to`). |
| `repopPeriodMinutes` | integer | How often the area repops, in minutes. Must be positive. |
| `rooms` | array | Rooms belonging to the area. |

Every room id in an area must fall inside that area's `roomIdRange`, and no two rooms
may share an id.

## Room

```json
{
  "id": 1,
  "name": "Meadow",
  "description": "A wide grassy meadow dotted with wildflowers. A worn path leads east.",
  "isSpecial": false,
  "exits": { "east": 2 },
  "mobileSpawns": [ "grayWolf" ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Unique room id, at least 1. |
| `name` | string | Room name. Required, non-empty. |
| `description` | string | Room description. Required, non-empty. |
| `isSpecial` | boolean | Optional (default `false`). Marks a room of interest such as a guild, shop or tavern. The map exporter highlights special rooms. |
| `exits` | object | Map of direction to destination room id. |
| `mobileSpawns` | string[] | Symbolic mobile ids that spawn in this room (e.g. `grayWolf`). Optional (default empty). Every id must reference a defined mobile. |

## Mobile

Each file in `Data/Mobiles/` defines one mobile (a creature or NPC). The file name is
free-form; by convention use the mobile id (for example `wolf.json`).

```json
{
  "id": "grayWolf",
  "shortName": "a gray wolf",
  "longName": "a gray wolf growls at you.",
  "description": "A lean gray wolf with matted fur and yellow eyes.",
  "keywords": [ "wolf", "gray", "graywolf" ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–20 letters or digits (for example `grayWolf`). Unique across all mobiles. |
| `shortName` | string | Short name used in actions, e.g. "a gray wolf bites you very hard." Required. |
| `longName` | string? | Room-view sentence, e.g. "a gray wolf growls at you." Optional; when absent the room view uses "*shortName* is standing here." |
| `description` | string | Shown when the mobile is examined. Required. |
| `keywords` | string[] | Words a player can use to refer to the mobile. At least one required. |

## Exits and directions

The world is six-way. Valid exit directions are:

`east`, `west`, `north`, `south`, `up`, `down`

Direction keys are case-insensitive when loading, but are always written in lowercase.
Each direction may appear at most once per room. Exit targets are room ids and are
resolved after all areas are loaded, so an exit may point at a room in another area.

## Validation

Data is validated when loaded. Loading fails with a `GameDataException` when, for
example:

- an area or room is missing its name or description;
- a room id lies outside its area's `roomIdRange`, or is duplicated within the area;
- the same room id appears in more than one area;
- `repopPeriodMinutes` is not positive;
- an exit names an unknown direction, repeats a direction, or points at a room that
  does not exist.

## Game settings

`Data/Settings.json` holds global settings.

```json
{ "startingRoomId": 1, "port": 4000, "defaultPlayer": null }
```

If `Data/Settings.local.json` exists, it replaces `Settings.json` entirely (no merging)
and is used instead. That file is git-ignored for per-machine overrides.
`GameLoader.SettingsFileUsed` reports which file was read.

| Field | Type | Description |
| --- | --- | --- |
| `startingRoomId` | integer | Room where new players appear. Must reference an existing room. |
| `port` | integer | TCP port the server listens on. Must be between 1 and 65535. Defaults to 4000. |
| `defaultPlayer` | string? | Optional. When set, every connecting client skips login and the main menu and enters the game directly as this player. Must reference an existing player. |

## Accounts

Each account lives in its own directory, bucketed by the first letter of its name:

```
Data/Accounts/a/admin/account.json
```

An account is an authentication identity; one account can own several players.

```json
{
  "name": "admin",
  "passwordHash": "pbkdf2-sha256$100000$...$..."
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Unique account name (case-insensitive). |
| `passwordHash` | string | PBKDF2 hash of the password, see below. |

Passwords are never stored in plaintext. The hash format is
`pbkdf2-sha256$<iterations>$<base64 salt>$<base64 hash>`. Produce one with
`Account.SetPassword` (or `PasswordHasher.Hash`) and verify with
`Account.VerifyPassword`. Hand-editing a hash is error-prone; prefer a tool or a
short helper that calls `Account.SetPassword` and serializes the result.

## Players

Each player lives in a directory named after the player, nested under its owning
account:

```
Data/Accounts/a/admin/hero/player.json
Data/Accounts/a/admin/hero/logs/
```

```json
{
  "name": "Hero",
  "role": "owner"
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Unique player name (case-insensitive). |
| `role` | string | One of `player`, `builder`, `admin`, `owner`. Defaults to `player`. |

The directory path is the source of truth for ownership: a player belongs to the
account whose directory contains it, and `account.json` next to it defines that
account. The owning account name is therefore not stored in `player.json`. Player
log files are written to the `logs/` directory beside `player.json`.

Paths are managed by `AccountPaths`, which buckets accounts by the lowercased first
letter of the account name and lowercases account and player directory names.

Roles, in increasing order of privilege:

| Role | Purpose |
| --- | --- |
| `player` | Regular player. |
| `builder` | Can create and edit areas, rooms and other content. |
| `admin` | Administrative powers. |
| `owner` | Full control of the game. |

Role values are case-insensitive when loaded and written in lowercase. Enums are
serialized as strings throughout the data files.

