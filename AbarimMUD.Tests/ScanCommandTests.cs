using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class ScanCommandTests
{
	private static Mobile CreateMobile(string id, string name) => new()
	{
		Id = id,
		ShortName = name,
		Description = "A mobile.",
		Keywords = { id },
		Level = 1,
		Hitpoints = 10,
		AggroType = AggroType.None,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static (Game Game, Player Player, List<string> Output) CreateGame(
		bool populateAdjacentRooms)
	{
		var center = new Room { Id = 1, Name = "Center", Description = "The center room." };
		var east = new Room { Id = 2, Name = "East", Description = "The east room." };
		var north = new Room { Id = 3, Name = "North", Description = "The north room." };
		var far = new Room { Id = 4, Name = "Far", Description = "A distant room." };
		center.Exits[Direction.East] = east;
		center.Exits[Direction.North] = north;
		if (populateAdjacentRooms)
		{
			east.AddMobileSpawn("eastMobile");
			north.AddMobileSpawn("northMobile");
			far.AddMobileSpawn("farMobile");
		}

		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms = { center, east, north, far },
		};
		area.BuildSpawnSlots();
		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = center },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[]
			{
				CreateMobile("eastMobile", "an east mobile"),
				CreateMobile("northMobile", "a north mobile"),
				CreateMobile("farMobile", "a far mobile"),
			},
			playerClasses: new[]
			{
				new PlayerClass
				{
					Id = "warrior",
					Name = "Warrior",
					Description = "A warrior.",
					StartingHitpoints = 100,
					StartingMana = 100,
					StartingMoves = 100,
				},
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		game.RespawnAreas();

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["warrior"],
		};
		game.AddPlayerInstance(player, center);
		var output = new List<string>();
		return (game, player, output);
	}

	private static CommandContext CreateContext(Player player, List<string> output) =>
		new(
			player,
			"scan",
			string.Empty,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);

	[Fact]
	public void ScanCommand_ReportsWhenNoAdjacentMobilesExist()
	{
		var (_, player, output) = CreateGame(populateAdjacentRooms: false);

		new ScanCommand().Execute(CreateContext(player, output));

		Assert.NotEmpty(output);
	}

	[Fact]
	public void ScanCommand_ReportsAdjacentMobiles()
	{
		var (_, player, output) = CreateGame(populateAdjacentRooms: true);

		new ScanCommand().Execute(CreateContext(player, output));

		Assert.True(output.Count >= 3);
	}

	[Fact]
	public void ScanCommand_DoesNotChangePlayerState()
	{
		var (game, player, output) = CreateGame(populateAdjacentRooms: true);

		new ScanCommand().Execute(CreateContext(player, output));

		Assert.Same(game.GetStartingRoom(), player.CurrentRoom);
		Assert.True(player.IsAlive);
	}
}
