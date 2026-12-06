using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Networking;

/// <summary>
/// The telnet server. A background callback accepts connections; the main thread then runs
/// a single blocking pulse loop that drains player input, ticks activities, and flushes
/// output — all on one thread with plain synchronous calls. Only the socket read/write is
/// asynchronous, inside <see cref="TelnetClient"/>.
/// </summary>
public sealed class GameServer
{
	private static readonly TimeSpan Pulse = TimeSpan.FromMilliseconds(250);

	private readonly Game _game;
	private readonly GameStore _store;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();
	private readonly ConcurrentQueue<TcpClient> _newClients = new();
	private readonly List<GameSession> _sessions = new();
	private readonly ActivityScheduler _activities;

	private Socket? _listener;
	private volatile bool _stopping;

	public GameServer(Game game, GameStore store)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_store = store ?? throw new ArgumentNullException(nameof(store));
		_activities = new ActivityScheduler(game, ex => _logger.Error(ex, "Activity failed."));
	}

	/// <summary>Runs the server on the calling thread until <see cref="Stop"/> is called.</summary>
	public void Run(CancellationToken cancellationToken = default)
	{
		var endpoint = new IPEndPoint(IPAddress.Any, _game.Settings.Port);
		_listener = new Socket(IPAddress.Any.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		_listener.Bind(endpoint);
		_listener.Listen(10);
		_listener.BeginAccept(EndAccept, _listener);
		_logger.Info("Listening for connections on port {Port}.", _game.Settings.Port);

		using var registration = cancellationToken.Register(Stop);

		try
		{
			while (!_stopping)
			{
				var start = DateTime.UtcNow;

				AddNewSessions();
				ProcessInput();
				_activities.Tick();
				FlushOutput();

				var elapsed = DateTime.UtcNow - start;
				var wait = Pulse - elapsed;
				if (wait > TimeSpan.Zero)
					Thread.Sleep(wait);
			}
		}
		finally
		{
			Shutdown();
		}
	}

	public void Stop() => _stopping = true;

	private void EndAccept(IAsyncResult result)
	{
		var listener = (Socket)result.AsyncState!;

		try
		{
			var socket = listener.EndAccept(result);
			_newClients.Enqueue(new TcpClient { Client = socket });
		}
		catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
		{
			return;
		}

		if (_stopping)
			return;

		try
		{
			listener.BeginAccept(EndAccept, listener);
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private void AddNewSessions()
	{
		while (_newClients.TryDequeue(out var client))
		{
			var endpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
			_logger.Info("Client connected from {Endpoint}.", endpoint);

			var stream = client.GetStream();
			var connection = new TelnetClient(stream);
			var session = new GameSession(
				_game,
				new AccountService(_game, _store),
				new PlayerService(_game, _store),
				connection,
				_store.DataDirectory);

			client.NoDelay = true;
			_sessions.Add(session);
			session.Start();
		}
	}

	private void ProcessInput()
	{
		foreach (var session in _sessions)
		{
			if (!session.IsActive)
				continue;

			while (session.IsActive)
			{
				var line = session.Connection.TryTakeLine();
				if (line is null)
					break;

				session.Process(line);
			}
		}
	}

	private void FlushOutput()
	{
		for (var i = _sessions.Count - 1; i >= 0; i--)
		{
			var session = _sessions[i];

			if (!session.IsActive)
			{
				session.Disconnect();
				_ = session.Connection.FlushAsync();
				_sessions.RemoveAt(i);
				continue;
			}

			// Queued background write; does not block the pulse.
			_ = session.Connection.FlushAsync();
		}
	}

	private void Shutdown()
	{
		foreach (var session in _sessions)
			session.Disconnect();

		_sessions.Clear();
		_listener?.Close();
		_listener = null;
	}
}
