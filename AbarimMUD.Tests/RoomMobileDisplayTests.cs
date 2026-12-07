using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public class RoomMobileDisplayTests
{
	private static (CommandContext Context, List<string> Output) CreateContext(Room room, params Mobile[] mobiles)
	{
		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { room },
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = room.Id  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles);

		game.RespawnAreas();
		GameContext.Game = game;

		var output = new List<string>();
		var connection = new TextConnection(new StringReader(""), new StringWriter());
		var actor = game.AddPlayerInstance(new Player { Name = "Hero", Account = new Account { Name = "acct" } }, room);
		var context = new CommandContext(
			actor,
			string.Empty,
			string.Empty,
			connection,
			output.Add);

		return (context, output);
	}

	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		LongName = "a gray wolf growls at you.",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 3,
		Hitpoints = 25,
		Attacks =
		{
			new Attack
			{
				AttackType = AttackType.Bite,
				AttackBonus = 2,
				MinimumDamage = 2,
				MaximumDamage = 5,
			},
		},
	};

	[Fact]
	public void Room_ShowsMobileLongName()
	{
		var room = new Room { Id = 1, Name = "Glade", Description = "A glade." };
		room.AddMobileSpawn("grayWolf");

		var (context, output) = CreateContext(room, CreateWolf());

		RoomRenderer.Show(context);

		Assert.Contains("a gray wolf growls at you.", output);
	}

	[Fact]
	public void Room_ShowsMobileFallbackWhenNoLongName()
	{
		var wolf = CreateWolf();
		wolf.LongName = null;

		var room = new Room { Id = 1, Name = "Glade", Description = "A glade." };
		room.AddMobileSpawn("grayWolf");

		var (context, output) = CreateContext(room, wolf);

		RoomRenderer.Show(context);

		Assert.Contains("a gray wolf is standing here.", output);
	}

	[Fact]
	public void Room_ShowsMultipleMobilesInOrder()
	{
		var citizen = new Mobile
		{
			Id = "citizen",
			ShortName = "a citizen",
			Description = "A citizen.",
			Keywords = { "citizen" },
			Level = 1,
			Hitpoints = 10,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
		};

		var room = new Room { Id = 1, Name = "Square", Description = "A square." };
		room.AddMobileSpawn("citizen");
		room.AddMobileSpawn("grayWolf");

		var (context, output) = CreateContext(room, citizen, CreateWolf());

		RoomRenderer.Show(context);

		var citizenIndex = output.IndexOf("a citizen is standing here.");
		var wolfIndex = output.IndexOf("a gray wolf growls at you.");
		Assert.True(citizenIndex >= 0 && wolfIndex >= 0);
		Assert.True(citizenIndex < wolfIndex, "Mobiles should render in spawn order.");
	}

	[Fact]
	public void Room_WithNoMobilesShowsNoExtraLines()
	{
		var room = new Room { Id = 1, Name = "Empty", Description = "An empty room." };

		var (context, output) = CreateContext(room);

		RoomRenderer.Show(context);

		Assert.Contains("Empty", output);
		Assert.Contains("Exits: none.", output);
	}

	[Fact]
	public void Room_ShowsOtherPlayersButNotTheViewer()
	{
		var room = new Room { Id = 1, Name = "Glade", Description = "A glade." };

		var (context, output) = CreateContext(room);
		context.Game.AddPlayerInstance(new Player { Name = "Aragorn", Account = new Account { Name = "acct" } }, room);

		RoomRenderer.Show(context);

		Assert.Contains("Aragorn is here.", output);
		Assert.DoesNotContain("Hero is here.", output);
	}

	[Fact]
	public void Room_ShowsFightingCreaturesInsteadOfTheirIdleDescription()
	{
		var room = new Room { Id = 1, Name = "Glade", Description = "A glade." };
		room.AddMobileSpawn("grayWolf");

		var (context, output) = CreateContext(room, CreateWolf());
		var hero = (Player)context.Actor;
		hero.Class = new PlayerClass { StartingHitpoints = 50 };
		hero.RestoreAll();
		var wolf = context.Game.MobileInstances.Single();
		context.Game.StartFight(hero, wolf);

		RoomRenderer.Show(context);

		Assert.Contains("a gray wolf is fighting Hero.", output);
		Assert.DoesNotContain("a gray wolf growls at you.", output);
	}
}
