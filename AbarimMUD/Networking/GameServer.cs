using System.Net;
using System.Net.Sockets;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Model.Activities;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Networking;

public sealed class GameServer
{
	private readonly Game _game;
	private readonly GameStore _store;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();
	private readonly CancellationTokenSource _shutdown = new();
	private readonly IReadOnlyList<BaseActivity> _activities;

	public GameServer(Game game, GameStore store)
		: this(game, store, null)
	{
	}

	public GameServer(Game game, GameStore store, IEnumerable<BaseActivity>? activities)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_store = store ?? throw new ArgumentNullException(nameof(store));
		_activities = (activities ?? CreateDefaultActivities(game)).ToList();
	}

	private static IEnumerable<BaseActivity> CreateDefaultActivities(Game game) => new BaseActivity[]
	{
		new RespawnActivity(game),
	};

	public async Task RunAsync(CancellationToken cancellationToken = default)
	{
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken,
			_shutdown.Token);

		var listener = new TcpListener(IPAddress.Any, _game.Settings.Port);
		listener.Start();
		_logger.Info("Listening for connections on port {Port}.", _game.Settings.Port);

		var activityTask = RunActivitiesAsync(linked.Token);

		try
		{
			while (!linked.IsCancellationRequested)
			{
				TcpClient tcpClient;
				try
				{
					tcpClient = await listener.AcceptTcpClientAsync(linked.Token);
				}
				catch (OperationCanceledException)
				{
					break;
				}

				_ = HandleClientAsync(tcpClient, linked.Token);
			}
		}
		finally
		{
			listener.Stop();
			await activityTask;
		}
	}

	/// <summary>
	/// Runs every activity on the shortest interval any of them needs, executing each
	/// activity when its own period has elapsed.
	/// </summary>
	private async Task RunActivitiesAsync(CancellationToken cancellationToken)
	{
		if (_activities.Count == 0)
			return;

		var nextDue = _activities.ToDictionary(a => a, a => a.Period);

		try
		{
			// Run everything once at startup so the world is populated immediately.
			foreach (var activity in _activities)
			{
				activity.RunActivity(DateTime.UtcNow);
				nextDue[activity] = activity.Period;
			}

			while (!cancellationToken.IsCancellationRequested)
			{
				var wait = nextDue.Values.Min();
				await Task.Delay(wait, cancellationToken);

				foreach (var activity in _activities)
				{
					nextDue[activity] -= wait;
					if (nextDue[activity] > TimeSpan.Zero)
						continue;

					try
					{
						activity.RunActivity(DateTime.UtcNow);
						_logger.Debug("Ran activity {Activity}.", activity.GetType().Name);
					}
					catch (Exception ex)
					{
						_logger.Error(ex, "Activity {Activity} failed.", activity.GetType().Name);
					}

					nextDue[activity] += activity.Period;
				}
			}
		}
		catch (OperationCanceledException)
		{
			// Shutting down.
		}
	}

	public void Stop() => _shutdown.Cancel();

	private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken cancellationToken)
	{
		var endpoint = tcpClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
		_logger.Info("Client connected from {Endpoint}.", endpoint);

		try
		{
			await using var stream = tcpClient.GetStream();
			await using var client = new TelnetClient(stream);

			var session = new GameSession(
				_game,
				new AccountService(_game, _store),
				new PlayerService(_game, _store),
				client,
				_store.DataDirectory);

			await session.RunAsync(cancellationToken);
		}
		catch (OperationCanceledException)
		{
			// Server shutting down.
		}
		catch (IOException ex)
		{
			_logger.Info(ex, "Connection with {Endpoint} ended.", endpoint);
		}
		catch (Exception ex)
		{
			_logger.Error(ex, "Unhandled error for client {Endpoint}.", endpoint);
		}
		finally
		{
			tcpClient.Dispose();
			_logger.Info("Client disconnected: {Endpoint}.", endpoint);
		}
	}
}
