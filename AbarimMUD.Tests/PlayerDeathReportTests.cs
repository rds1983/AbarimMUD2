using AbarimMUD.Combat;
using AbarimMUD.Console;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class PlayerDeathReportTests
{
	private static PlayerClass CreateClass() => new()
	{
		Id = "warrior",
		Name = "Warrior",
		Description = "A warrior.",
		StartingHitpoints = 100,
		StartingMana = 100,
		StartingMoves = 100,
	};

	private static (Game Game, Room Room) CreateGame()
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		return (game, room);
	}

	private static Player CreatePlayer(string name, Role role, Room room, Game game)
	{
		var player = new Player
		{
			Name = name,
			Account = new Account { Name = name.ToLowerInvariant() },
			Role = role,
			Class = CreateClass(),
		};
		game.AddPlayerInstance(player, room);
		return player;
	}

	private static StringWriter AttachSession(Player player)
	{
		var output = new StringWriter();
		player.Session = new GameSession(
			new TextConnection(new StringReader(""), output));
		return output;
	}

	[Fact]
	public void PlayerDeath_IsReportedToBuilders()
	{
		var (game, room) = CreateGame();
		var builder = CreatePlayer("Builder", Role.Builder, room, game);
		var ordinary = CreatePlayer("Ordinary", Role.Player, room, game);
		var victim = CreatePlayer("Aragorn", Role.Player, room, game);
		var builderOutput = AttachSession(builder);
		var ordinaryOutput = AttachSession(ordinary);

		var killer = new MobileInstance(
			new Mobile
			{
				Id = "wolf",
				ShortName = "a gray wolf",
				Description = "A wolf.",
				Keywords = { "wolf" },
				Level = 1,
				Hitpoints = 10,
			},
			room);

		var events = new List<FightEvent>();
		DeathHandler.Process(victim, killer, events.Add);

		Assert.NotEmpty(builderOutput.ToString());
		Assert.Empty(ordinaryOutput.ToString());
	}
}
