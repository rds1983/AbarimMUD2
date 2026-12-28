using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class MobileAggroActivityTests
{
	private static Mobile CreateMobile(AggroType aggroType) => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 1,
		Hitpoints = 10,
		AggroType = aggroType,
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
		AggroType aggroType,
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
		area.BuildSpawnSlots();
		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile(aggroType) },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);
		foreach (var player in players)
			game.AddPlayerInstance(player, room);

		return (game, room, wolf);
	}

	private static Player AddSession(Player player)
	{
		player.Session = new GameSession(
			new TextConnection(new StringReader(string.Empty), new StringWriter()));
		return player;
	}

	[Fact]
	public void Period_IsOneSecond()
	{
		Assert.Equal(TimeSpan.FromSeconds(1), new MobileAggroActivity().Period);
	}

	[Fact]
	public void ActivityScheduler_IncludesMobileAggroActivity()
	{
		var scheduler = new ActivityScheduler();

		Assert.Contains(scheduler.Activities, activity => activity is MobileAggroActivity);
	}

	[Fact]
	public void Run_AggroMobileAttacksPlayer()
	{
		var hero = AddSession(CreatePlayer("Hero"));
		var (game, _, wolf) = CreateGame(AggroType.Aggro, hero);

		new MobileAggroActivity().Run();

		Assert.False(game.Settings.EnablePlayerKilling);
		Assert.True(wolf.IsFighting);
		Assert.True(hero.IsFighting);
		Assert.Single(game.Fights);
	}

	[Fact]
	public void Run_NoneMobileDoesNotAttack()
	{
		var hero = CreatePlayer("Hero");
		var (game, _, wolf) = CreateGame(AggroType.None, hero);

		new MobileAggroActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.False(hero.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_AttacksStaffWithoutIgnoreAggro()
	{
		var builder = CreatePlayer("Builder", Role.Builder);
		var (game, _, wolf) = CreateGame(AggroType.Aggro, builder);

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
		var (game, _, wolf) = CreateGame(AggroType.Aggro, builder);

		new MobileAggroActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.False(builder.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_SkipsDeadPlayers()
	{
		var hero = CreatePlayer("Hero");
		var (game, _, wolf) = CreateGame(AggroType.Aggro, hero);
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
		var (game, room, wolf) = CreateGame(AggroType.Aggro, hero, other);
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
		var (game, _, wolf) = CreateGame(AggroType.Aggro, first, second);

		new MobileAggroActivity().Run();

		Assert.True(wolf.IsFighting);
		Assert.True(first.IsFighting);
		Assert.False(second.IsFighting);
		Assert.Single(game.Fights);
	}

	[Fact]
	public void Run_ProtectiveMobileWarnsThreeTimesThenAttacks()
	{
		var hero = AddSession(CreatePlayer("Hero"));
		var (_, _, wolf) = CreateGame(AggroType.Protective, hero);
		var activity = new MobileAggroActivity(new Random(1));

		activity.Run();
		Assert.NotNull(wolf.ProtectiveState);
		Assert.Equal(1, wolf.ProtectiveState!.Warnings);
		Assert.Same(hero, wolf.ProtectiveState.Target);
		Assert.False(wolf.IsFighting);

		for (var i = 0; i < 3; i++)
			activity.Run();
		Assert.Equal(1, wolf.ProtectiveState!.Warnings);
		Assert.False(wolf.IsFighting);

		activity.Run();
		Assert.Equal(2, wolf.ProtectiveState!.Warnings);
		Assert.False(wolf.IsFighting);

		for (var i = 0; i < 4; i++)
			activity.Run();
		Assert.Equal(3, wolf.ProtectiveState!.Warnings);
		Assert.False(wolf.IsFighting);

		for (var i = 0; i < 3; i++)
			activity.Run();
		Assert.False(wolf.IsFighting);

		activity.Run();
		Assert.True(wolf.IsFighting);
		Assert.True(hero.IsFighting);
		Assert.Null(wolf.ProtectiveState);
	}

	[Fact]
	public void Run_ProtectiveMobileChangesTargetWhenTargetLeaves()
	{
		var hero = CreatePlayer("Hero");
		var other = CreatePlayer("Other");
		var (_, room, wolf) = CreateGame(AggroType.Protective, hero, other);
		var activity = new MobileAggroActivity(new Random(1));

		activity.Run();
		var firstTarget = wolf.ProtectiveState!.Target!;
		var remaining = ReferenceEquals(firstTarget, hero) ? other : hero;
		firstTarget.MoveTo(new Room { Id = 2, Name = "Elsewhere", Description = "Another room." });

		activity.Run();
		Assert.Same(remaining, wolf.ProtectiveState!.Target);
		Assert.Equal(1, wolf.ProtectiveState.Warnings);

		for (var i = 0; i < 11; i++)
			activity.Run();
		Assert.False(wolf.IsFighting);

		activity.Run();
		Assert.True(wolf.IsFighting);
		Assert.True(remaining.IsFighting);
		Assert.False(firstTarget.IsFighting);
	}

	[Fact]
	public void Run_ProtectiveMobileResetsWhenAllPlayersLeaveForFourSeconds()
	{
		var hero = CreatePlayer("Hero");
		var (game, room, wolf) = CreateGame(AggroType.Protective, hero);
		var activity = new MobileAggroActivity(new Random(1));

		activity.Run();
		Assert.NotNull(wolf.ProtectiveState);
		var elsewhere = new Room { Id = 2, Name = "Elsewhere", Description = "Another room." };
		hero.MoveTo(elsewhere);

		for (var i = 0; i < 3; i++)
			activity.Run();
		Assert.NotNull(wolf.ProtectiveState);

		activity.Run();
		Assert.Null(wolf.ProtectiveState);

		game.AddPlayerInstance(hero, room);
		activity.Run();
		Assert.NotNull(wolf.ProtectiveState);
		Assert.Equal(1, wolf.ProtectiveState!.Warnings);

		for (var i = 0; i < 11; i++)
			activity.Run();
		Assert.False(wolf.IsFighting);

		activity.Run();
		Assert.True(wolf.IsFighting);
		Assert.True(hero.IsFighting);
	}

	[Fact]
	public void Run_ProtectiveMobileImmediatelyAttacksFightingPlayer()
	{
		var hero = CreatePlayer("Hero");
		var other = CreatePlayer("Other");
		var (game, room, wolf) = CreateGame(AggroType.Protective, hero, other);
		var activity = new MobileAggroActivity(new Random(1));

		activity.Run();
		Assert.NotNull(wolf.ProtectiveState);

		var opponent = new MobileInstance(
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
		game.StartFight(hero, opponent);

		activity.Run();

		Assert.True(wolf.IsFighting);
		Assert.Null(wolf.ProtectiveState);
		Assert.True(hero.IsFighting);
		Assert.False(other.IsFighting);
	}

	[Fact]
	public void Run_ProtectiveMobileIgnoresPlayersWithIgnoreAggro()
	{
		var builder = CreatePlayer("Builder", Role.Builder);
		builder.IgnoreAggro = true;
		var (game, _, wolf) = CreateGame(AggroType.Protective, builder);

		new MobileAggroActivity().Run();

		Assert.Null(wolf.ProtectiveState);
		Assert.False(wolf.IsFighting);
		Assert.Empty(game.Fights);
	}
}
