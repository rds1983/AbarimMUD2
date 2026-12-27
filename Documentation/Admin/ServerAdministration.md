# Server Administration

This guide covers running and configuring an AbarimMUD server. For player-facing
commands see the [player guide](../Player/GettingStarted.md).

## Running the server

```sh
dotnet run --project AbarimMUD -- <data-directory>
```

The first argument is the path to the data directory (for example `Data`). The engine
loads all game data from that directory, then listens for telnet connections.

Connect with any telnet client:

```sh
telnet localhost 4000
```

Press `Ctrl+C` in the server console to shut down cleanly.

## Game settings

Global settings live in `Data/settings.json`. The server reads them at startup, so
changes require a restart.

```json
{
  "startingRoomId": 1,
  "port": 4000,
  "defaultPlayer": null,
  "hitpointsRegenPercentPerMinute": 5,
  "manaRegenPercentPerMinute": 5,
  "movesRegenPercentPerMinute": 5,
  "unarmedMinDamage": 1,
  "unarmedMaxDamage": 4,
  "fightRoundSeconds": 3,
  "enablePlayerKilling": false,
  "peaceRegenMultiplier": 2,
  "npcWanderChance": 15
}
```

### Local settings overrides

If a file named `settings.local.json` exists in the data directory, it is loaded on top
of `settings.json`: every setting it defines overrides the same setting from
`settings.json`, and any setting it omits keeps its `settings.json` value. This is meant
for your own machine: `settings.local.json` is git-ignored, so you can point the server
at a different port (or set a `defaultPlayer`) without committing those changes.

The server logs which file supplied the final values:

```
Using settings file .../Data/settings.local.json.
```

The local file may be partial; it only needs the settings you want to change.

| Setting | Type | Description |
| --- | --- | --- |
| `startingRoomId` | integer | Room id where players appear when they enter the world. Must reference an existing room. Required. |
| `port` | integer | TCP port the server listens on, between 1 and 65535. Defaults to `4000` when omitted. |
| `defaultPlayer` | string or null | Optional. When set, every connecting client skips the login and main-menu steps and enters the world directly as this player. If the named player does not exist, the setting is ignored and clients use the normal login flow. Leave as `null` or omit it for normal login. While the default player is already in the game, new connections fall back to the normal login flow instead of taking it over. |
| `hitpointsRegenPercentPerMinute` | integer | Percentage of a creature's natural hit points regenerated per minute, 0–100. Defaults to `5` when omitted. Applied every second as a fraction. |
| `manaRegenPercentPerMinute` | integer | Percentage of a creature's natural mana regenerated per minute, 0–100. Defaults to `5`. |
| `movesRegenPercentPerMinute` | integer | Percentage of a creature's natural movement points regenerated per minute, 0–100. Defaults to `5`. |
| `unarmedMinDamage` | integer | Minimum damage of a player's bare-handed attack. At least 1. Defaults to `1`. |
| `unarmedMaxDamage` | integer | Maximum damage of a player's bare-handed attack. At least the minimum. Defaults to `4`. |
| `fightRoundSeconds` | integer | Seconds a fight waits after its last round before running the next. At least 1. Defaults to `3`. |
| `enablePlayerKilling` | boolean | When `true`, players may attack other players with `kill`. When `false` (the default), players cannot attack other players, though aggressive mobiles can still attack players. |
| `peaceRegenMultiplier` | number | Multiplier applied to all regeneration while a creature is not fighting. At least 0; `1` disables the bonus. Defaults to `2`. |
| `npcWanderChance` | integer | Percentage chance, 0–100, that each eligible non-sentinel mobile wanders on a `MobileWanderActivity` run (every 30 seconds). Defaults to `15`. |

### Notes

- **`startingRoomId`** is validated at startup. If it points at a room that does not
  exist, the server refuses to start.
- **`port`** must be free. If another process is already bound to it, startup fails.
  Remember to open the port in your firewall for remote players.
- **`defaultPlayer`** is a convenience for testing or single-player setups. Because it
  bypasses authentication, anyone who can reach the port enters the game as that
  player — do not combine it with a publicly reachable server. Only the first connection
  takes the default player; while that player is in the game, further connections use the
  normal login flow. If the named player does not exist, the setting is ignored.
- **Regeneration** percentages are a fraction of each creature's *natural* maximum — the
  value derived from class and level for players, or the definition's `hitpoints` for
  mobiles. Boosts from equipment or spells (a later feature) never change the rate.
  A creature that has been reduced to zero hit points does not regenerate.
- **`enablePlayerKilling`** is off by default, so players cannot attack each other. Turn it on
  only if you want open player-versus-player combat; there is no other consent step.
  Aggressive mobiles still attack ordinary players regardless of this setting.

## Reconnecting

Each player is in the game through at most one connection at a time. If a player logs in
while they are already in the game, the server says so and asks whether to reconnect:

```
Aragorn is already in the game.
Reconnect and disconnect the existing session? (y/n):
```

- **y** — the existing session is disconnected (it is told the connection was replaced)
  and the new connection takes over the player, who keeps their current room and state.
- **n** — nothing changes; the new connection returns to the main menu, and the existing
  session keeps playing.

The default player is handled differently: a second connection while they are in the game
simply skips the auto-play shortcut and shows the normal login instead of prompting.

## Where data lives

All game data is JSON under the data directory. As an administrator you will mostly
touch:

| Path | Contents |
| --- | --- |
| `Data/settings.json` | Server and game settings (above) |
| `Data/areas/*.json` | Areas and their rooms |
| `Data/accounts/<letter>/<account>/account.json` | Accounts, with hashed passwords |
| `Data/accounts/<letter>/<account>/<player>/player.json` | Players and their roles |
| `Data/accounts/<letter>/<account>/<player>/logs/` | Per-player session logs |

See the [data reference](GameData.md) for the full JSON shapes.

## Player logs

When a player enters the game, the server starts recording their session to a daily
log file:

```
Data/accounts/<letter>/<account>/<player>/logs/<year-month-day>.txt
```

Each line is prefixed with a `[HH:mm:ss]` timestamp. Player input is logged with a
`> ` prefix, followed by the server's response, so you get a full transcript:

```
[01:34:47] === Hero entered the game ===
[01:34:47] Meadow
[01:34:47] A wide grassy meadow dotted with wildflowers. A worn path leads east.
[01:34:47] Exits: east.
[01:34:47] > east
[01:34:47] Path
...
[01:34:48] > quit
[01:34:48] You return to the main menu.
[01:34:48] === Hero left the game ===
```

- Logging only runs while a player is in the game; the menu stages are not recorded.
- Transcripts are plain text (color codes are stripped).
- The folder is created on first login; older files are not rotated or deleted
  automatically, so prune them yourself if disk usage matters.

## Accounts and roles

Players authenticate with an account, then choose or create a character. Accounts can
be created in-game through the registration flow; you do not need to hand-edit JSON
for normal operation.

Roles, in increasing order of privilege:

| Role | Purpose |
| --- | --- |
| `player` | Regular player |
| `builder` | Content creation |
| `admin` | Administrative powers |
| `owner` | Full control of the game |

The first player ever created in a game becomes the `owner`.

### Staff commands

Some commands are limited by role and are hidden from players who do not qualify: they do
not appear in their `help`, and typing them behaves like an unknown command.

| Command | Minimum role | Effect |
| --- | --- | --- |
| `award xp\|sp\|gold <amount> <player>` | `admin` | Grants experience (`xp`), skill points (`sp`) or gold (`gold`) to the named player (online or offline), for example `award xp 10000 rds`, `award sp 2 rds` or `award gold 50 rds`. Applies any level ups, saves the player, and tells the target if they are online. |
| `force <creature> <command>` | `builder` | Makes a creature in your current room run a command, e.g. `force guard east` or `force rds look`. You are told "You forced ... to do ...", while the command's own output goes to the target (a player target is also told that you forced them). Refused when the target is you or outranks you. |
| `spawn mobile <mobileId>` | `builder` | Spawns a mobile in your current room. Use a global mobile id like `spawn mobile grayWolf`, or an area-mobile numeric id like `spawn mobile 4` for the current area. |

### Connection notifications

While you are in the game as a builder or higher, you are told whenever another player
enters, leaves, reconnects, or loses their link, including their IP address:

```
Aragorn has entered the game from 203.0.113.7.
Aragorn has left the game from 203.0.113.7.
Aragorn has lost link from 203.0.113.7.
Aragorn has reconnected from 203.0.113.7.
```

Ordinary players do not receive these messages. A player reconnecting through the
takeover flow (see [Reconnecting](#reconnecting)) is reported as "reconnected" by their
new session, not as both a disconnect and an entry.

## Troubleshooting

- **"Data directory does not exist"** — the path passed on the command line is wrong
  or relative to the wrong working directory.
- **"Failed to load game data"** — read the logged exception; it names the file or
  field that is invalid (for example a starting room or exit that points at a missing
  room).
- **"Port must be between 1 and 65535"** — fix `port` in `settings.json`.
