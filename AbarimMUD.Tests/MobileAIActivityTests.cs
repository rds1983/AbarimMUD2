using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class MobileAIActivityTests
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
		Assert.Equal(TimeSpan.FromSeconds(1), new MobileAIActivity().Period);
	}

	[Fact]
	public void ActivityScheduler_IncludesMobileAIActivity()
	{
		var scheduler = new ActivityScheduler();

		Assert.Contains(scheduler.Activities, activity => activity is MobileAIActivity);
	}

	[Fact]
	public void Run_AggroMobileAttacksPlayer()
	{
		var hero = AddSession(CreatePlayer("Hero"));
		var (game, _, wolf) = CreateGame(AggroType.Aggro, hero);

		new MobileAIActivity().Run();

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

		new MobileAIActivity().Run();

		Assert.False(wolf.IsFighting);
		Assert.False(hero.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Run_AttacksStaffWithoutIgnoreAggro()
	{
		var builder = CreatePlayer("Builder", Role.Builder);
		var (game, _, wolf) = CreateGame(AggroType.Aggro, builder);

		new MobileAIActivity().Run();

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

		new MobileAIActivity().Run();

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

		new MobileAIActivity().Run();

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

		new MobileAIActivity().Run();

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

		new MobileAIActivity().Run();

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
		var activity = new MobileAIActivity();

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
		var activity = new MobileAIActivity();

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
		var activity = new MobileAIActivity();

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
		var activity = new MobileAIActivity();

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

		new MobileAIActivity().Run();

		Assert.Null(wolf.ProtectiveState);
		Assert.False(wolf.IsFighting);
		Assert.Empty(game.Fights);
	}


	private static Room CreateWanderRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static Mobile CreateWanderMobile(string id = "grayWolf", MobileFlags flags = MobileFlags.None) => new()
	{
		Id = id,
		ShortName = id,
		Description = "A mobile.",
		Keywords = { id },
		Level = 1,
		Hitpoints = 10,
		Flags = flags,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static Area CreateWanderArea(int from, int to, params Room[] rooms) => new()
	{
		Name = $"Area {from}",
		Description = "Desc",
		IdRange = new IdRange(from, to),
		RepopPeriodMinutes = 5,
		Rooms = rooms.ToList(),
	};

	private static Game CreateWanderGame(
		Area[] areas,
		Mobile[] mobiles,
		int wanderChance = 100)
	{
		var game = new Game(
			new World(areas),
			new GameSettings
			{
				StartingRoom = new Room { Id = areas[0].Rooms[0].Id },
				NpcWanderChance = wanderChance,
			},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		return game;
	}

	[Fact]
	public void Run_MovesAnIdleMobileWithinItsArea()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		foreach (var direction in Enum.GetValues<Direction>())
			meadow.Exits[direction] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateWanderArea(1, 10, meadow, forest);
		var game = CreateWanderGame(new[] { area }, new[] { CreateWanderMobile() });
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Same(forest, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_LeavesSentinelMobileInPlace()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		var guard = CreateWanderMobile("cityGuard");
		var area = CreateWanderArea(1, 10, meadow, forest);
		area.Mobiles.Add(new AreaMobile
		{
			Id = 7,
			Mobile = guard,
			FlagsOverride = MobileFlags.Sentinel,
		});
		meadow.AddAreaMobileSpawn(7);
		var game = CreateWanderGame(new[] { area }, new[] { guard });
		game.RespawnAreas();
		var instance = Assert.Single(game.MobileInstances);
		Assert.Equal(MobileFlags.Sentinel, instance.Definition.Flags);

		new MobileAIActivity().Run();

		Assert.Same(meadow, instance.CurrentRoom);
	}

	[Fact]
	public void Run_LeavesFightingMobileInPlace()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		meadow.AddMobileSpawn("cityGuard");
		var area = CreateWanderArea(1, 10, meadow, forest);
		var game = CreateWanderGame(
			new[] { area },
			new[] { CreateWanderMobile("grayWolf"), CreateWanderMobile("cityGuard") });
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances, m => m.Name == "grayWolf");
		var guard = Assert.Single(game.MobileInstances, m => m.Name == "cityGuard");
		game.StartFight(wolf, guard);

		new MobileAIActivity().Run();

		Assert.Same(meadow, wolf.CurrentRoom);
		Assert.Same(meadow, guard.CurrentRoom);
	}

	[Fact]
	public void Run_DoesNotCrossIntoAnotherArea()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		meadow.Exits[Direction.North] = new Room { Id = 11 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateWanderArea(1, 10, meadow);
		var other = CreateWanderArea(11, 20, CreateWanderRoom(11, "Elsewhere"));
		var game = CreateWanderGame(new[] { area, other }, new[] { CreateWanderMobile() });
		game.RespawnArea(area);
		var wolf = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Same(meadow, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_MovesWhenWanderChanceIsFull()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		foreach (var direction in Enum.GetValues<Direction>())
			meadow.Exits[direction] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateWanderArea(1, 10, meadow, forest);
		var game = CreateWanderGame(new[] { area }, new[] { CreateWanderMobile() }, wanderChance: 100);
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Same(forest, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_SkipsWhenWanderChanceIsZero()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		foreach (var direction in Enum.GetValues<Direction>())
			meadow.Exits[direction] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateWanderArea(1, 10, meadow, forest);
		var game = CreateWanderGame(new[] { area }, new[] { CreateWanderMobile() }, wanderChance: 0);
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Same(meadow, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_HealerWaitsTenSecondsBeforeFirstHealAndBetweenCasts()
	{
		var room = CreateWanderRoom(1, "Infirmary");
		var healAbility = new Ability
		{
			Id = "cureLightWounds",
			Name = "Cure Light Wounds",
			Description = "Heals wounds.",
			Type = AbilityType.Spell,
			ManaCost = 10,
			HitToUser = "You feel better.",
			HitToRoom = "{target.Name} feels better.",
			InstantEffects =
			{
				new InstantEffect { Type = InstantEffectType.Heal, Power = new ValueRange(20, 20) },
			},
		};
		var healerDefinition = new Mobile
		{
			Id = "healer",
			ShortName = "the healer",
			Description = "A healer.",
			Keywords = { "healer" },
			Level = 5,
			Mana = 1000,
			Hitpoints = 250,
			Flags = MobileFlags.Sentinel | MobileFlags.Healer,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
			Abilities = { [new Ability { Id = "cureLightWounds" }] = 0 },
		};
		room.AddMobileSpawn("healer");
		var area = CreateWanderArea(1, 10, room);
		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { healerDefinition },
			abilities: new[] { healAbility },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		game.RespawnAreas();
		var hero = CreatePlayer("Hero");
		game.AddPlayerInstance(hero, room);
		hero.TakeDamage(50);
		var healer = Assert.Single(game.MobileInstances);
		Assert.Equal(1000, healer.MaxMana);
		Assert.Equal(1000, healer.CurrentMana);
		var activity = new MobileAIActivity();

		activity.Run();
		Assert.Equal(50, hero.CurrentHitpoints);
		Assert.Equal(1000, healer.CurrentMana);

		for (var i = 0; i < 9; i++)
			activity.Run();
		Assert.Equal(50, hero.CurrentHitpoints);
		Assert.Equal(1000, healer.CurrentMana);

		activity.Run();
		Assert.Equal(70, hero.CurrentHitpoints);
		Assert.Equal(990, healer.CurrentMana);

		for (var i = 0; i < 9; i++)
			activity.Run();
		Assert.Equal(70, hero.CurrentHitpoints);
		Assert.Equal(990, healer.CurrentMana);

		activity.Run();
		Assert.Equal(90, hero.CurrentHitpoints);
		Assert.Equal(980, healer.CurrentMana);
	}

	[Fact]
	public void Run_HealerIgnoresHealthyPlayers()
	{
		var room = CreateWanderRoom(1, "Infirmary");
		var healAbility = new Ability
		{
			Id = "cureLightWounds",
			Name = "Cure Light Wounds",
			Description = "Heals wounds.",
			Type = AbilityType.Spell,
			ManaCost = 10,
			InstantEffects =
			{
				new InstantEffect { Type = InstantEffectType.Heal, Power = new ValueRange(20, 20) },
			},
		};
		var healerDefinition = new Mobile
		{
			Id = "healer",
			ShortName = "the healer",
			Description = "A healer.",
			Keywords = { "healer" },
			Level = 5,
			Mana = 1000,
			Hitpoints = 250,
			Flags = MobileFlags.Sentinel | MobileFlags.Healer,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
			Abilities = { [new Ability { Id = "cureLightWounds" }] = 0 },
		};
		room.AddMobileSpawn("healer");
		var area = CreateWanderArea(1, 10, room);
		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { healerDefinition },
			abilities: new[] { healAbility },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		game.RespawnAreas();
		var hero = CreatePlayer("Hero");
		game.AddPlayerInstance(hero, room);
		var healer = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Equal(hero.MaxHitpoints, hero.CurrentHitpoints);
		Assert.Equal(1000, healer.CurrentMana);
	}

	[Fact]
	public void Run_AggroMobileAttacksInsteadOfWandering()
	{
		var meadow = CreateWanderRoom(1, "Meadow");
		var forest = CreateWanderRoom(2, "Forest");
		foreach (var direction in Enum.GetValues<Direction>())
			meadow.Exits[direction] = new Room { Id = 2 };
		var baseWolf = CreateWanderMobile();
		var area = CreateWanderArea(1, 10, meadow, forest);
		area.Mobiles.Add(new AreaMobile
		{
			Id = 7,
			Mobile = baseWolf,
			AggroTypeOverride = AggroType.Aggro,
		});
		meadow.AddAreaMobileSpawn(7);
		var game = CreateWanderGame(new[] { area }, new[] { baseWolf }, wanderChance: 100);
		var hero = CreatePlayer("Hero");
		game.AddPlayerInstance(hero, meadow);
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileAIActivity().Run();

		Assert.Same(meadow, wolf.CurrentRoom);
		Assert.True(wolf.IsFighting);
		Assert.True(hero.IsFighting);
	}
}
