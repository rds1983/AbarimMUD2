# Server

AbarimMUD runs as a telnet server. Each accepted connection gets its own
`GameSession` running against the shared `Game` and `GameStore`.

## Startup

```sh
dotnet run --project AbarimMUD -- <data-directory>
```

The server loads game data, then listens for TCP connections on the port from
`Data/Settings.json`. Press `Ctrl+C` to shut down cleanly.

Game data is read by the loaders in `AbarimMUD/Serialization/` (namespace
`AbarimMUD.Serialization`): `GameLoader` drives the rest, using `WorldLoader` (areas),
`MobileLoader` (mobiles) and `PlayerClassLoader` (player classes) to build the `Game`.

## Networking

| Type | Responsibility |
| --- | --- |
| `GameServer` | Listens on the configured port and spawns a session per client |
| `TelnetClient` | Stream wrapper: strips telnet IAC negotiation, normalizes CRLF, handles backspace |
| `IClientConnection` | Abstraction the session talks to (telnet, console, or in-memory) |
| `TextConnection` | Adapts `TextReader`/`TextWriter` to `IClientConnection` for tests and console |

`TelnetClient` implements just enough of the protocol to interoperate with standard
clients:

- `IAC WILL/WONT/DO/DONT <option>` sequences are consumed and ignored.
- `IAC SB ... IAC SE` subnegotiation blocks are skipped.
- `IAC IAC` is interpreted as a literal `0xFF` byte.
- Output newlines are emitted as CRLF.

No telnet options (echo, line mode, character set) are negotiated; clients should
send input line by line.

## Concurrency

The server runs one blocking pulse loop on the main thread (see `GameServer.Run`). Each
pulse:

1. adopts newly accepted connections,
2. drains each session's input lines and processes them,
3. ticks the activity scheduler,
4. flushes each session's queued output.

Sessions and activities are plain synchronous code; game state is only ever touched by
this one thread, so it needs no locks. The only asynchronous code is the raw socket I/O
inside `TelnetClient`: a background read pump parses bytes into complete lines, and
output is queued and written on flush (serialized so writes never interleave).

The split is therefore: **all game logic is single-threaded; only the socket send/receive
is asynchronous.** `GameStore` file writes happen on the pulse thread as part of
`Register` / `CreatePlayer`.

## Game context

The game has a few process-wide singletons: the loaded `Game` and its `GameStore`. They
are held by the static `GameContext` (`AbarimMUD/GameContext.cs`), which exposes each as a
settable property:

```csharp
GameContext.Game = game;
GameContext.Store = store;
```

`Program` sets them once at startup; every other type reads them from `GameContext`
instead of taking them as constructor parameters. That keeps constructors focused on the
state a type actually owns — a `GameSession` takes only its connection, and handlers take
only their session. `AccountService` and `PlayerService` hold no state, so they are
static: call `AccountService.Register(...)`, `PlayerService.CreatePlayer(...)` directly.

## Session handlers

A `GameSession` owns the connection and shared state, and dispatches each input line to its
current `Handler`. Handlers model the session's stages — `LoginHandler`, `MainMenuHandler`,
`GameHandler` — and switch stages by assigning `GameSession.CurrentHandler`, whose `OnSet`
renders the new screen. This replaces long `async` menu loops with small synchronous state
machines, following the reference engine's approach.

## Relogin and session ownership

A player is in the game through at most one session, recorded directly on
`Player.Session` (which is `null` while offline). Because a player points at its own
session, no separate registry or lookup is needed.

- `EnterGameplay` sets `Player.Session`; `EndGameplay` clears it — but only if this session
  still owns the player, so a replaced session's cleanup never removes the player who now
  belongs to a newer session.
- If the default player is already in the game (`Player.Session` is not `null`, checked in
  `Start`), a new connection skips the auto-play shortcut and shows the normal login.
- When a player who is already in the game is chosen from the main menu,
  `MainMenuHandler` asks for confirmation. On **y** it calls `Kick` on the old session
  (which sends a message and ends it) and the new session takes over; on **n** nothing
  changes.

## Activities

The pulse loop calls `ActivityScheduler.Tick()` every pulse (see
[the game data reference](GameData.md#activities)). It runs each activity that is enabled
and due, inline on the pulse thread; `Enabled` is checked every tick, so activities can be
paused and resumed at runtime. An exception in one activity is logged and does not stop the
others.

## Shutdown

`Program` registers a `Ctrl+C` handler that calls `GameServer.Stop`, cancels the accept
loop, and lets the process exit. In-flight sessions observe the cancellation token and
end.
