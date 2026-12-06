using System.Net;
using System.Net.Sockets;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Networking;

public sealed class GameServer
{
	private readonly Game _game;
	private readonly GameStore _store;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();
	private readonly CancellationTokenSource _shutdown = new();

	public GameServer(Game game, GameStore store)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_store = store ?? throw new ArgumentNullException(nameof(store));
	}

	public async Task RunAsync(CancellationToken cancellationToken = default)
	{
		using var linked = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken,
			_shutdown.Token);

		// One thread owns the world: player commands and activities both run here, one at a
		// time. Socket I/O stays on the thread pool and only hands work to this loop.
		using var loop = new GameLoop(
			_game,
			ex => _logger.Error(ex, "Game loop error."));

		var listener = new TcpListener(IPAddress.Any, _game.Settings.Port);
		listener.Start();
		_logger.Info("Listening for connections on port {Port}.", _game.Settings.Port);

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

				_ = HandleClientAsync(tcpClient, loop, linked.Token);
			}
		}
		finally
		{
			listener.Stop();
		}
	}

	public void Stop() => _shutdown.Cancel();

	private async Task HandleClientAsync(
		TcpClient tcpClient,
		GameLoop loop,
		CancellationToken cancellationToken)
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
				loop,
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
