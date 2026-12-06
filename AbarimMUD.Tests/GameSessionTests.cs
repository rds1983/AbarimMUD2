using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;

namespace AbarimMUD.Tests;

public sealed class GameSessionTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-session-tests-" + Guid.NewGuid().ToString("N"));

	private readonly Game _game;
	private readonly GameStore _store;

	public GameSessionTests()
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

		_game = new Game(world, new GameSettings { StartingRoomId = 1 }, Array.Empty<Account>(), Array.Empty<Player>());
		_store = new GameStore(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private async Task<string> RunAsync(string input, bool supportsColor = false)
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

	[Fact]
	public async Task RegisterThenLoginAndQuit()
	{
		// Register logs straight into the main menu, then log out and log back in.
		var output = await RunAsync("2\nhero\nsecret\nq\n1\nhero\nsecret\nq\nq\n");

		Assert.Contains("Account 'hero' created.", output);
		Assert.Contains("Welcome back, hero.", output);
		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public async Task CreatePlayerThenPlayAndMove()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +   // register (lands in main menu)
			"2\nAragorn\n" +        // create player
			"1\n1\n" +              // play first player
			"east\n" +              // move east
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Player 'Aragorn' created with role Owner.", output);
		Assert.Contains("Meadow", output);
		Assert.Contains("Forest", output);
	}

	[Fact]
	public async Task QuitFromWelcomeEndsSession()
	{
		var output = await RunAsync("q\n");

		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public async Task LoginWithWrongPasswordIsRejected()
	{
		// Register (auto-login), log out, then attempt a bad login.
		var output = await RunAsync("2\nhero\nsecret\nq\n1\nhero\nwrong\nq\n");

		Assert.Contains("Invalid account name or password.", output);
	}

	[Fact]
	public async Task RoomDisplay_DoesNotListThePlayerThemselves()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Meadow", output);
		Assert.DoesNotContain("Aragorn is here", output);
	}

	[Fact]
	public async Task RoomDisplay_ColorsOutputWhenSupported()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: true);

		Assert.Contains("\u001b[", output);
	}

	[Fact]
	public async Task BlockedMoveReportsNoExit()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"west\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("You can't go west from here.", output);
	}

	[Fact]
	public async Task Help_ListsAvailableCommands()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"help\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Available commands:", output);
		Assert.Contains("north (n)", output);
		Assert.Contains("look (l)", output);
		Assert.Contains("quit (q)", output);
	}

	[Fact]
	public async Task UnknownCommand_PointsToHelp()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"dance\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Type 'help' for a list of commands.", output);
	}

	[Fact]
	public async Task Look_RepeatsCurrentRoom()
	{
		var output = await RunAsync(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"east\n" +
			"look\n" +
			"quit\n" +
			"q\nq\n");

		// The room is shown on entry, after moving, and again on 'look'.
		var forestCount = output.Split("Forest").Length - 1;
		Assert.True(forestCount >= 2, $"Expected Forest at least twice, found {forestCount}.");
	}
}
