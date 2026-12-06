using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;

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
					Exits = { [Direction.East] = 2 },
				},
				new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
			},
		},
	});

	private async Task<string> RunAsync(GameSettings settings, string input)
	{
		var account = new Account { Name = "hero" };
		account.SetPassword("secret");
		var player = new Player { Name = "Aragorn", AccountName = "hero" };

		var game = new Game(CreateWorld(), settings, new[] { account }, new[] { player });
		var store = new GameStore(_dataDirectory);

		var writer = new StringWriter();
		var session = new GameSession(
			game,
			new AccountService(game, store),
			new PlayerService(game, store),
			new TextConnection(new StringReader(input), writer),
			new GameLoop(game),
			_dataDirectory);

		await session.RunAsync();
		return writer.ToString();
	}

	[Fact]
	public async Task DefaultPlayer_SkipsMenusAndEntersGame()
	{
		var settings = new GameSettings { StartingRoomId = 1, DefaultPlayer = "aragorn" };

		var output = await RunAsync(settings, "east\nquit\n");

		Assert.Contains("Entering the world as Aragorn.", output);
		Assert.Contains("Meadow", output);
		Assert.Contains("Forest", output);
		Assert.DoesNotContain("== AbarimMUD ==", output);
		Assert.DoesNotContain("Main menu", output);
	}

	[Fact]
	public async Task DefaultPlayer_QuitEndsConnectionWithoutMenuMessage()
	{
		var settings = new GameSettings { StartingRoomId = 1, DefaultPlayer = "Aragorn" };

		var output = await RunAsync(settings, "quit\n");

		Assert.Contains("Goodbye.", output);
		Assert.DoesNotContain("You return to the main menu.", output);
	}

	[Fact]
	public void Game_RejectsUnknownDefaultPlayer()
	{
		var settings = new GameSettings { StartingRoomId = 1, DefaultPlayer = "ghost" };

		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			settings,
			Array.Empty<Account>(),
			Array.Empty<Player>()));
	}

	[Fact]
	public void Settings_NormalizesBlankDefaultPlayerToNull()
	{
		var settings = new GameSettings { StartingRoomId = 1, DefaultPlayer = "   " };

		settings.Validate();

		Assert.Null(settings.DefaultPlayer);
	}
}
