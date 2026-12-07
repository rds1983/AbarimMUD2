using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Model;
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

	private readonly Logger _logger = LogManager.GetCurrentClassLogger();
	private readonly ConcurrentQueue<TcpClient> _newClients = new();
	private readonly List<GameSession> _sessions = new();
	private readonly ActivityScheduler _activities;

	private Socket? _listener;
	private volatile bool _stopping;

	public GameServer()
	{
		_activities = new ActivityScheduler(ex => _logger.Error(ex, "Activity failed."));
	}

	private static Game Game => GameContext.Game;

	/// <summary>Runs the server on the calling thread until <see cref="Stop"/> is called.</summary>
	public void Run(CancellationToken cancellationToken = default)
	{
		var endpoint = new IPEndPoint(IPAddress.Any, Game.Settings.Port);
		_listener = new Socket(IPAddress.Any.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		_listener.Bind(endpoint);
		_listener.Listen(10);
		_listener.BeginAccept(EndAccept, _listener);
		_logger.Info("Listening for connections on port {Port}.", Game.Settings.Port);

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
			var endpoint = client.Client.RemoteEndPoint as IPEndPoint;
			var address = endpoint?.Address.ToString() ?? "unknown";
			_logger.Info("Client connected from {Endpoint}.", client.Client.RemoteEndPoint);

			var stream = client.GetStream();
			var connection = new TelnetClient(stream);
			var session = new GameSession(connection, address);

			client.NoDelay = true;
			_sessions.Add(session);
			session.Start();
		}
	}

	private void ProcessInput()
	{
		foreach (var session in _sessions)
		{
			// A dropped connection ends the session; treat it as a lost link.
			if (session.IsActive && !session.Connection.IsConnected)
				session.Disconnect("lost link");

			if (!session.IsActive)
				continue;

			while (session.IsActive)
			{
				var line = session.Connection.TryTakeLine();
				if (line is null)
					break;

				session.Process(line);
			}

			// Run commands that were queued behind a command lag once it has expired.
			session.Tick();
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
