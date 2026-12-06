using System.Net;
using System.Net.Sockets;
using System.Text;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class GameServerTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-server-tests-" + Guid.NewGuid().ToString("N"));

	private readonly Game _game;
	private readonly GameServer _server;
	private readonly CancellationTokenSource _serverCts = new();
	private readonly Task _serverTask;
	private readonly int _port;

	public GameServerTests()
	{
		Directory.CreateDirectory(_dataDirectory);

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms =
				{
					new Room
					{
						Id = 1,
						Name = "Meadow",
						Description = "A grassy meadow.",
						Exits = { [Direction.East] = 2 },
					},
					new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
				},
			},
		});

		var port = GetFreePort();
		_game = new Game(
			world,
			new GameSettings { StartingRoomId = 1, Port = port },
			Array.Empty<Account>(),
			Array.Empty<Player>());

		var store = new GameStore(_dataDirectory);
		GameContext.Game = _game;
		GameContext.Store = store;
		GameContext.Sessions = new AbarimMUD.Console.SessionRegistry();

		_server = new GameServer();
		_port = port;
		_serverTask = Task.Run(() => _server.Run(_serverCts.Token));
	}

	private int Port => _port;

	public void Dispose()
	{
		_serverCts.Cancel();
		try
		{
			_serverTask.Wait(TimeSpan.FromSeconds(5));
		}
		catch (AggregateException)
		{
		}

		_serverCts.Dispose();

		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private static int GetFreePort()
	{
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		var port = ((IPEndPoint)listener.LocalEndpoint).Port;
		listener.Stop();
		return port;
	}

	[Fact]
	public async Task Server_AcceptsConnectionAndServesWelcomeMenu()
	{
		using var client = new TcpClient();
		await ConnectWithRetryAsync(client, Port);

		using var stream = client.GetStream();
		var received = await ReadUntilAsync(stream, "q) Quit");
		Assert.Contains("AbarimMUD", received);

		await SendLineAsync(stream, "q");
		var farewell = await ReadUntilAsync(stream, "Goodbye.");
		Assert.Contains("Goodbye.", farewell);
	}

	[Fact]
	public async Task Server_LoginWithCrlfLineEndingsReachesMainMenu()
	{
		// Register an account in the same game instance the server uses.
		AbarimMUD.Services.AccountService.Register("hero", "secret");

		using var client = new TcpClient();
		await ConnectWithRetryAsync(client, Port);

		using var stream = client.GetStream();
		await ReadUntilAsync(stream, "q) Quit");

		// Telnet clients send CRLF; the lone LF must not leak as an extra line.
		await SendLineAsync(stream, "1");
		var accountPrompt = await ReadUntilAsync(stream, "Account name");
		Assert.Contains("Account name", accountPrompt);

		await SendLineAsync(stream, "hero");
		await ReadUntilAsync(stream, "Password:");
		await SendLineAsync(stream, "secret");

		var mainMenu = await ReadUntilAsync(stream, "Main menu");
		Assert.Contains("Welcome back, hero.", mainMenu);

		await SendLineAsync(stream, "q");
		await SendLineAsync(stream, "q");
	}

	private static async Task SendLineAsync(Stream stream, string line)
	{
		var bytes = Encoding.ASCII.GetBytes(line + "\r\n");
		await stream.WriteAsync(bytes);
		await stream.FlushAsync();
	}

	private static async Task ConnectWithRetryAsync(TcpClient client, int port)
	{
		for (var attempt = 0; attempt < 50; attempt++)
		{
			try
			{
				await client.ConnectAsync(IPAddress.Loopback, port);
				return;
			}
			catch (SocketException) when (attempt < 49)
			{
				await Task.Delay(50);
			}
		}
	}

	private static async Task<string> ReadUntilAsync(Stream stream, string marker)
	{
		var builder = new StringBuilder();
		var buffer = new byte[1024];

		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
		while (!builder.ToString().Contains(marker))
		{
			var read = await stream.ReadAsync(buffer, timeout.Token);
			if (read == 0)
				break;

			builder.Append(Encoding.ASCII.GetString(buffer, 0, read));
		}

		return builder.ToString();
	}
}
