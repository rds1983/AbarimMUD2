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

Game logic runs on a single thread — the `GameLoop`. It owns one `BlockingCollection`
queue and executes work items one at a time, in order, with plain synchronous method
calls. Because only that thread ever touches `Game`, its state needs no locks.

Socket I/O stays off the game loop, on the thread pool:

- A session reads lines with `IClientConnection.ReadLineAsync` on the pool.
- Each in-game command is handed to the loop via `GameLoop.InvokeAsync` and runs there
  (`BaseCommand.Execute`), then the session continues reading.
- Output is queued to a per-session ordered channel and written asynchronously, so
  writes never block the loop and never interleave on the stream.

The split is therefore: **all shared game state is single-threaded; only send/receive
of player data is asynchronous.**

`GameStore` file writes happen on the loop (as part of `Register` / `CreatePlayer`).

## Activities

The `GameLoop` also pumps activities (see
[the game data reference](GameData.md#activities)). When its queue is idle the loop
sleeps until either work arrives or the next activity is due, then runs due activities
inline before returning to the queue. An activity with `Enabled = false` is never run.
An exception in one activity is logged and does not stop the others.

## Shutdown

`Program` registers a `Ctrl+C` handler that calls `GameServer.Stop`, cancels the accept
loop, and lets the process exit. In-flight sessions observe the cancellation token and
end.
