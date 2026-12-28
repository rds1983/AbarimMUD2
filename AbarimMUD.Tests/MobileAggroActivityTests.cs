using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class MobileAggroActivityTests
{
	private static Mobile CreateMobile(MobileFlags flags) => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 1,
		Hitpoints = 10,
		Flags = flags,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static Player CreatePlayer(string name, Role role = Role.Player) => new()
	{
		Name = name,
		Account = new Account { Name = "acct" },
		Role = role,
		Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		},
	};

	private static (Game Game, Room Room, MobileInstance Wolf) CreateGame(
		MobileFlags flags,
		params Player[] players)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		room.AddMobileSpawn("grayWolf");
		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms = { room },
		};
		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile(flags) },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);
		foreach (var player in players)
			game.AddPlayerInstance(player, room);

		return (game, room, wolf);
	}

	[Fact]
	public void Period_IsTwoSeconds()
	{
		Assert.Equal(TimeSpan.FromSeconds(2), new MobileAggroActivity().Period);
	}

	[Fact]
	public void ActivityScheduler_IncludesMobileAggroActivity()
	{
		var scheduler = new ActivityScheduler();

		Assert.Contains(scheduler.Activities, activity => activity is MobileAggroActivity);
	}

	[Fact]
	public void Run_AggressiveMobileAttacksPlayer()
	{
		var hero = CreatePlayer("Hero");
		var output = new StringWriter();
		hero.Session = new GameSession(
			new TextConnection(new StringReader(string.Empty), output));
		var (game, _, wolf) = CreateGame(MobileFlags.Aggressive, hero);

		new MobileAggroActivity().Run();

		Assert.False(game.Settings.EnablePlayerKilling);
		Assert.True(wolf.IsFighting);
		Assert.True(hero.IsFighting);
		Assert.Single(game.Fights);
		Assert.NotEmpty(output.ToString());
	}

	[Fact]
	public void Run_NonAggressiveMobileDoesNotAttack()
	{
		var hero = CreatePlayer("Hero");
		var (game, _, wolf) = CreateGame(MobileFlags.None, hero);

		new MobileAggroActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.False(hero.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_AttacksStaffWithoutIgnoreAggro()
	{
		var builder = CreatePlayer("Builder", Role.Builder);
		var (game, _, wolf) = CreateGame(MobileFlags.Aggressive, builder);

		new MobileAggroActivity().Run();

		Assert.True(wolf.IsFighting);
		Assert.True(builder.IsFighting);
		Assert.Single(game.Fights);
	}

	[Fact]
	public void Run_SkipsPlayersWithIgnoreAggro()
	{
		var builder = CreatePlayer("Builder", Role.Builder);
		builder.IgnoreAggro = true;
		var (game, _, wolf) = CreateGame(MobileFlags.Aggressive, builder);

		new MobileAggroActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.False(builder.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_SkipsDeadPlayers()
	{
		var hero = CreatePlayer("Hero");
		var (game, _, wolf) = CreateGame(MobileFlags.Aggressive, hero);
		hero.TakeDamage(hero.CurrentHitpoints);

		new MobileAggroActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_SkipsFightingMobile()
	{
		var hero = CreatePlayer("Hero");
		var other = CreatePlayer("Other");
		var (game, room, wolf) = CreateGame(MobileFlags.Aggressive, hero, other);
		var bystander = CreatePlayer("Bystander");
		game.AddPlayerInstance(bystander, room);
		var guard = new MobileInstance(
			new Mobile
			{
				Id = "cityGuard",
				ShortName = "a city guard",
				Description = "A guard.",
				Keywords = { "guard" },
				Level = 1,
				Hitpoints = 100,
				Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
			},
			room);
		game.StartFight(wolf, guard);

		new MobileAggroActivity().Run();

		Assert.Single(game.Fights);
		Assert.False(hero.IsFighting);
		Assert.False(other.IsFighting);
		Assert.False(bystander.IsFighting);
	}

	[Fact]
	public void Run_AttacksOnlyTheFirstEligiblePlayer()
	{
		var first = CreatePlayer("First");
		var second = CreatePlayer("Second");
		var (game, _, wolf) = CreateGame(MobileFlags.Aggressive, first, second);

		new MobileAggroActivity().Run();

		Assert.True(wolf.IsFighting);
		Assert.True(first.IsFighting);
		Assert.False(second.IsFighting);
		Assert.Single(game.Fights);
	}
}
