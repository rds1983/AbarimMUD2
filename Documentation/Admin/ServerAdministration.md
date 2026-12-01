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

Global settings live in `Data/Settings.json`. The server reads them at startup, so
changes require a restart.

```json
{
  "startingRoomId": 1,
  "port": 4000,
  "defaultPlayer": null
}
```

### Local settings override

If a file named `Settings.local.json` exists in the data directory, it is used
**instead of** `Settings.json` — the two are not merged. This is meant for your own
machine: `Settings.local.json` is git-ignored, so you can point the server at a
different port (or set a `defaultPlayer`) without committing those changes.

When an override is in effect, the server logs which file it used:

```
Using settings file .../Data/Settings.local.json.
```

The local file must be a complete settings object; missing fields fall back to their
defaults, not to the values in `Settings.json`.

| Setting | Type | Description |
| --- | --- | --- |
| `startingRoomId` | integer | Room id where players appear when they enter the world. Must reference an existing room. Required. |
| `port` | integer | TCP port the server listens on, between 1 and 65535. Defaults to `4000` when omitted. |
| `defaultPlayer` | string or null | Optional. When set, every connecting client skips the login and main-menu steps and enters the world directly as this player. Must reference an existing player. Leave as `null` or omit it for normal login. |

### Notes

- **`startingRoomId`** is validated at startup. If it points at a room that does not
  exist, the server refuses to start.
- **`port`** must be free. If another process is already bound to it, startup fails.
  Remember to open the port in your firewall for remote players.
- **`defaultPlayer`** is a convenience for testing or single-player setups. Because it
  bypasses authentication, anyone who can reach the port enters the game as that
  player — do not combine it with a publicly reachable server.

## Where data lives

All game data is JSON under the data directory. As an administrator you will mostly
touch:

| Path | Contents |
| --- | --- |
| `Data/Settings.json` | Server and game settings (above) |
| `Data/Areas/*.json` | Areas and their rooms |
| `Data/Accounts/<letter>/<account>/account.json` | Accounts, with hashed passwords |
| `Data/Accounts/<letter>/<account>/<player>/player.json` | Players and their roles |
| `Data/Accounts/<letter>/<account>/<player>/logs/` | Per-player log files |

See the [developer data reference](../Developer/GameData.md) for the full JSON shapes.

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

## Troubleshooting

- **"Data directory does not exist"** — the path passed on the command line is wrong
  or relative to the wrong working directory.
- **"Failed to load game data"** — read the logged exception; it names the file or
  field that is invalid (for example a starting room or exit that points at a missing
  room).
- **"Port must be between 1 and 65535"** — fix `port` in `Settings.json`.
- **"Default player '…' does not exist"** — the `defaultPlayer` value in
  `Settings.json` does not match any player; correct the name or set it to `null`.
