using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;

namespace AbarimMUD.Tests;

public sealed class PlayerLogTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-log-tests-" + Guid.NewGuid().ToString("N"));

	private readonly Game _game;
	private readonly GameStore _store;

	public PlayerLogTests()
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

		_game = new Game(
			world,
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>());
		_store = new GameStore(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private async Task<string> RunAsync(string input, bool supportsColor)
	{
		var writer = new StringWriter();
		var session = new GameSession(
			_game,
			new AccountService(_game, _store),
			new PlayerService(_game, _store),
			new TextConnection(new StringReader(input), writer, supportsColor),
			new GameLoop(_game),
			_dataDirectory);

		await session.RunAsync();
		return writer.ToString();
	}

	private string ReadLogFile()
	{
		var path = AccountPaths.GetPlayerLogFilePath(
			_dataDirectory, "hero", "Aragorn", DateOnly.FromDateTime(DateTime.Now));
		return File.ReadAllText(path);
	}

	[Fact]
	public async Task Play_WritesDailyLogWithActionsAndResponses()
	{
		await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: false);

		var log = ReadLogFile();

		Assert.Contains("Aragorn entered the game", log);
		Assert.Contains("> east", log);
		Assert.Contains("Forest", log);
		Assert.Contains("Aragorn left the game", log);
	}

	[Fact]
	public async Task Play_LogContainsNoAnsiCodes()
	{
		await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: true);

		var log = ReadLogFile();

		Assert.False(log.Contains('\u001b'), "Log must not contain ANSI escape characters.");
		Assert.Contains("Forest", log);
	}

	[Fact]
	public async Task Play_NoLogFileBeforePlayerEntersGame()
	{
		// Register and stop at the main menu without playing a player.
		await RunAsync("2\nhero\nsecret\nq\nq\n", supportsColor: false);

		var path = AccountPaths.GetPlayerLogFilePath(
			_dataDirectory, "hero", "Aragorn", DateOnly.FromDateTime(DateTime.Now));
		Assert.False(File.Exists(path));
	}
}
