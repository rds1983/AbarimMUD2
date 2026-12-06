using AbarimMUD.Data;
using AbarimMUD.Model;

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

	private string Run(string input, bool supportsColor = false) =>
		SessionRunner.Run(_game, _store, _dataDirectory, input, supportsColor);

	[Fact]
	public void RegisterThenLoginAndQuit()
	{
		var output = Run("2\nhero\nsecret\nq\n1\nhero\nsecret\nq\nq\n");

		Assert.Contains("Account 'hero' created.", output);
		Assert.Contains("Welcome back, hero.", output);
		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public void CreatePlayerThenPlayAndMove()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Player 'Aragorn' created with role Owner.", output);
		Assert.Contains("Meadow", output);
		Assert.Contains("Forest", output);
	}

	[Fact]
	public void QuitFromWelcomeEndsSession()
	{
		var output = Run("q\n");

		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public void LoginWithWrongPasswordIsRejected()
	{
		var output = Run("2\nhero\nsecret\nq\n1\nhero\nwrong\nq\n");

		Assert.Contains("Invalid account name or password.", output);
	}

	[Fact]
	public void RoomDisplay_DoesNotListThePlayerThemselves()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Meadow", output);
		Assert.DoesNotContain("Aragorn is here", output);
	}

	[Fact]
	public void RoomDisplay_ColorsOutputWhenSupported()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: true);

		Assert.Contains("\u001b[", output);
	}

	[Fact]
	public void BlockedMoveReportsNoExit()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"west\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("You can't go west from here.", output);
	}

	[Fact]
	public void Help_ListsAvailableCommands()
	{
		var output = Run(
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
	public void UnknownCommand_PointsToHelp()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"dance\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Type 'help' for a list of commands.", output);
	}

	[Fact]
	public void Look_RepeatsCurrentRoom()
	{
		var output = Run(
			"2\nhero\nsecret\n" +
			"2\nAragorn\n" +
			"1\n1\n" +
			"east\n" +
			"look\n" +
			"quit\n" +
			"q\nq\n");

		var forestCount = output.Split("Forest").Length - 1;
		Assert.True(forestCount >= 2, $"Expected Forest at least twice, found {forestCount}.");
	}

	[Fact]
	public void RoomDisplay_ListsOtherPlayersInTheSameRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession(game);
		var (secondSession, _) = StartSession(game);

		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		// The first player looks again after the second has entered.
		firstSession.Process("look");

		Assert.Contains("Legolas is here.", firstConn.Output);
		Assert.DoesNotContain("Aragorn is here.", firstConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void EndGameplay_RemovesPlayerFromRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession(game);
		var (secondSession, secondConn) = StartSession(game);

		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);
		firstSession.EndGameplay();

		var before = secondConn.Output.Length;
		secondSession.Process("look");
		var lookOutput = secondConn.Output[before..];

		secondSession.Disconnect();
		firstSession.Disconnect();

		Assert.DoesNotContain("Aragorn is here.", lookOutput);
		Assert.Contains("Meadow", lookOutput);
	}

	private (Game Game, Player First, Player Second) CreateGameWithTwoPlayers()
	{
		var account = new Account { Name = "acct" };
		account.SetPassword("secret");
		var first = new Player { Name = "Aragorn", AccountName = account.Name };
		var second = new Player { Name = "Legolas", AccountName = account.Name };

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Meadow", Description = "A grassy meadow." } },
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoomId = 1 },
			new[] { account },
			new[] { first, second });

		return (game, first, second);
	}

	private (AbarimMUD.Console.GameSession Session, ScriptedConnection Connection) StartSession(Game game)
	{
		var connection = new ScriptedConnection(Array.Empty<string>());
		var session = new AbarimMUD.Console.GameSession(
			game,
			new AbarimMUD.Services.AccountService(game, _store),
			new AbarimMUD.Services.PlayerService(game, _store),
			connection,
			_dataDirectory);
		return (session, connection);
	}
}
