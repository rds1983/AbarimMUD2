# Game Data

All game data is stored as JSON under `Data/`. The engine never hardcodes game content;
it is read from these files at startup.

## Layout

| Path | Contents |
| --- | --- |
| `Data/Areas/*.json` | One file per area, including its rooms |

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
  "exits": { "east": 2 }
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Unique room id, at least 1. |
| `name` | string | Room name. Required, non-empty. |
| `description` | string | Room description. Required, non-empty. |
| `exits` | object | Map of direction to destination room id. |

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
