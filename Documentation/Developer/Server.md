# Server

AbarimMUD runs as a telnet server. Each accepted connection gets its own
`GameSession` running against the shared `Game` and `GameStore`.

## Startup

```sh
dotnet run --project AbarimMUD -- <data-directory>
```

The server loads game data, then listens for TCP connections on the port from
`Data/Settings.json`. Press `Ctrl+C` to shut down cleanly.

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

## Session handlers

A `GameSession` owns the connection and shared state, and dispatches each input line to its
current `Handler`. Handlers model the session's stages — `LoginHandler`, `MainMenuHandler`,
`GameHandler` — and switch stages by assigning `GameSession.CurrentHandler`, whose `OnSet`
renders the new screen. This replaces long `async` menu loops with small synchronous state
machines, following the reference engine's approach.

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
