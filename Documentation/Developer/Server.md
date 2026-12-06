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

Every client runs on its own task. Shared mutable state lives in `Game`, which guards
its account and player dictionaries with a lock and hands out read-only snapshots.
`GameStore` writes JSON files, so two clients registering at the same moment cannot
produce duplicate names because the name check and insert happen under the same lock
in `Game`.

## Activities

Alongside the accept loop the server runs background activities (see
[the game data reference](GameData.md#activities)). `GameServer` takes the list of
activities (defaulting to `RespawnActivity`) and runs each on its own `Period`, tracking
`LastRun`. All activities run once at startup and then on schedule; an exception in one
activity is logged and does not stop the others.

## Shutdown

`Program` registers a `Ctrl+C` handler that calls `GameServer.Stop`, cancels the accept
loop, and lets the process exit. In-flight sessions observe the cancellation token and
end.
