using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class LinkLossTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-link-loss-" + Guid.NewGuid().ToString("N"));

	public LinkLossTests() => Directory.CreateDirectory(_dataDirectory);

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	[Fact]
	public void LosingTheLink_KeepsThePlayerInTheirRoom()
	{
		var start = new Room { Id = 1, Name = "Start", Description = "A room." };
		var forest = new Room { Id = 2, Name = "Forest", Description = "A forest." };
		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { start, forest },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		GameContext.Store = new GameStore(_dataDirectory);

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "account" },
			Class = new PlayerClass
			{
				Id = "warrior",
				Name = "Warrior",
				Description = "A warrior.",
				StartingHitpoints = 100,
				StartingMana = 100,
				StartingMoves = 100,
			},
		};

		var session = new GameSession(new TextConnection(new StringReader(""), new StringWriter()));
		session.EnterGameplay(player, returnToMenu: false);
		player.MoveTo(forest);

		session.Disconnect("lost link");

		Assert.NotNull(game.FindPlayerInstance(player));
		Assert.Same(forest, player.CurrentRoom);
		Assert.Null(player.Session);
		Assert.False(session.IsActive);
	}
}
