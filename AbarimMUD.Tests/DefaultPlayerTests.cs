using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class DefaultPlayerTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-default-tests-" + Guid.NewGuid().ToString("N"));

	public DefaultPlayerTests()
	{
		Directory.CreateDirectory(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private static World CreateWorld() => new(new[]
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
					Exits = { [Direction.East] = new Room { Id = 2 } },
				},
				new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
			},
		},
	});

	private static readonly PlayerClass Warrior = new()
	{
		Id = "warrior",
		Name = "Warrior",
		Description = "A fighter.",
		StartingHitpoints = 200,
		StartingMana = 100,
		StartingMoves = 150,
		HitpointsPerLevel = 12,
		ManaPerLevel = 0,
		MovesPerLevel = 8,
	};

	private string Run(GameSettings settings, string input)
	{
		var account = new Account { Name = "hero" };
		account.SetPassword("secret");
		var player = new Player
		{
			Name = "Aragorn",
			Account = account,
			Class = Warrior,
		};

		var game = new Game(
			CreateWorld(), settings, new[] { account }, new[] { player }, playerClasses: new[] { Warrior });
		var store = new GameStore(_dataDirectory);

		return SessionRunner.Run(game, store, _dataDirectory, input);
	}

	[Fact]
	public void DefaultPlayer_SkipsMenusAndEntersGame()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 }, DefaultPlayer = new Player { Name = "aragorn" } };

		var output = Run(settings, "east\nquit\n");

		Assert.Contains("Entering the world as Aragorn.", output);
		Assert.Contains("Meadow", output);
		Assert.Contains("Forest", output);
		Assert.DoesNotContain("== AbarimMUD ==", output);
		Assert.DoesNotContain("Main menu", output);
	}

	[Fact]
	public void DefaultPlayer_QuitEndsConnectionWithoutMenuMessage()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 }, DefaultPlayer = new Player { Name = "Aragorn" } };

		var output = Run(settings, "quit\n");

		Assert.Contains("Goodbye.", output);
		Assert.DoesNotContain("You return to the main menu.", output);
	}

	[Fact]
	public void Game_ClearsUnknownDefaultPlayerWithoutThrowing()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 }, DefaultPlayer = new Player { Name = "ghost" } };

		var game = new Game(
			CreateWorld(),
			settings,
			Array.Empty<Account>(),
			Array.Empty<Player>());

		Assert.Null(game.Settings.DefaultPlayer);
	}

	[Fact]
	public void Settings_NormalizesBlankDefaultPlayerToNull()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 }, DefaultPlayer = new Player { Name = "   " } };

		settings.Validate();

		Assert.Null(settings.DefaultPlayer);
	}
}
