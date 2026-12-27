using AbarimMUD.Activities;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class RegenActivityTests
{
	public RegenActivityTests()
	{
		// Player stats (the unarmed attack range) read the game settings.
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		GameContext.Game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
	}

	private static Player CreatePlayerDefinition() => new()
	{
		Name = "Aragorn",
		Account = new Account { Name = "acct" },
		Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 120,
			StartingMana = 120,
			StartingMoves = 120,
		},
	};

	private static Player CreatePlayer(Room room)
	{
		var player = CreatePlayerDefinition();
		player.MoveTo(room);
		return player;
	}

	private static Game CreateGame(int hitpointsPercent = 5, int manaPercent = 5, int movesPercent = 5)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		room.AddMobileSpawn("grayWolf");

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings
			{
				StartingRoom = new Room { Id = 1 },
				HitpointsRegenPercentPerMinute = hitpointsPercent,
				ManaRegenPercentPerMinute = manaPercent,
				MovesRegenPercentPerMinute = movesPercent,
			},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[]
			{
				new Mobile
				{
					Id = "grayWolf",
					ShortName = "a gray wolf",
					Description = "A wolf.",
					Keywords = { "wolf" },
					Level = 3,
					Hitpoints = 120,
					Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
				},
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();

		GameContext.Game = game;
		return game;
	}

	[Fact]
	public void Period_IsOneSecond()
	{
		Assert.Equal(TimeSpan.FromSeconds(1), new RegenActivity().Period);
	}

	[Fact]
	public void Regenerate_AccumulatesAFractionBelowOnePoint()
	{
		var creature = CreatePlayer(new Room { Id = 1, Name = "Meadow", Description = "A meadow." });
		creature.RestoreAll();
		creature.TrySpendMana(10);
		var before = creature.CurrentMana;

		// 120 max at 5%/min is 0.1 per second.
		creature.Regenerate(0, 0.1, 0);

		Assert.Equal(before, creature.CurrentMana);
		Assert.Equal(0.1f, creature.CurrentManaFrac, 3);
	}

	[Fact]
	public void Regenerate_MovesWholePointsIntoTheAttribute()
	{
		var creature = CreatePlayer(new Room { Id = 1, Name = "Meadow", Description = "A meadow." });
		creature.RestoreAll();
		creature.TrySpendMana(50);
		var before = creature.CurrentMana;

		for (var i = 0; i < 10; i++)
			creature.Regenerate(0, 0.1, 0);

		Assert.Equal(before + 1, creature.CurrentMana);
		Assert.Equal(0f, creature.CurrentManaFrac, 3);
	}

	[Fact]
	public void Regenerate_DoesNotExceedTheMaximum()
	{
		var creature = CreatePlayer(new Room { Id = 1, Name = "Meadow", Description = "A meadow." });
		creature.RestoreAll();

		creature.Regenerate(1000, 1000, 1000);

		Assert.Equal(creature.MaxHitpoints, creature.CurrentHitpoints);
		Assert.Equal(creature.MaxMana, creature.CurrentMana);
		Assert.Equal(creature.MaxMoves, creature.CurrentMoves);
		Assert.Equal(0f, creature.CurrentManaFrac);
	}

	[Fact]
	public void Run_RegeneratesEveryCreatureUsingTheSettings()
	{
		var game = CreateGame();
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		player.TrySpendMana(50);

		new RegenActivity().Run();

		// 120 max mana at 5%/min adds 0.1 per second; doubled at peace, so 0.2 as a fraction.
		Assert.Equal(70, player.CurrentMana);
		Assert.Equal(0.2f, player.CurrentManaFrac, 3);

		// The mobile was already full, so it stays capped.
		var wolf = game.MobileInstances.Single();
		Assert.Equal(wolf.MaxHitpoints, wolf.CurrentHitpoints);
	}

	[Fact]
	public void Run_RegeneratesFasterOutOfCombat()
	{
		var game = CreateGame();
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		player.TrySpendMana(50);

		new RegenActivity().Run();

		// The default peace multiplier is 2, so 0.1 per second becomes 0.2.
		Assert.Equal(0.2f, player.CurrentManaFrac, 3);
	}

	[Fact]
	public void Run_UsesUnmultipliedRateWhileFighting()
	{
		var game = CreateGame();
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		player.TrySpendMana(50);
		game.StartFight(player, game.MobileInstances.Single());

		new RegenActivity().Run();

		// Fighting suspends the peace bonus, so only the base 0.1 per second accrues.
		Assert.Equal(0.1f, player.CurrentManaFrac, 3);
	}

	[Fact]
	public void Run_AddsAbsoluteRegenAndAppliesThePeaceMultiplier()
	{
		var game = CreateGame(hitpointsPercent: 0, manaPercent: 0, movesPercent: 0);
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		player.Skills.Add(new PlayerSkill(AbsoluteRegen(ModifierType.HitpointsRegenAbsolute, 60), 1));
		player.TakeDamage(50);
		var before = player.CurrentHitpoints;

		new RegenActivity().Run();

		// 60 flat hit points per minute, doubled by the default peace multiplier, is 2 a second.
		Assert.Equal(before + 2, player.CurrentHitpoints);
	}

	private static Skill AbsoluteRegen(ModifierType modifier, int amount) => new()
	{
		Id = "regen",
		Name = "Regen",
		Description = "Regenerates faster.",
		Class = new PlayerClass { Id = "warrior" },
		Levels = { new SkillLevel { Modifiers = { [modifier] = amount } } },
	};

	[Fact]
	public void Run_AppliesTemporaryAffectWithoutPeaceMultiplier()
	{
		var game = CreateGame(hitpointsPercent: 0, manaPercent: 0, movesPercent: 0);
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		var ability = CreatePotionAbility("potionOfHealing", ModifierType.HitpointsRegenAbsolute2);
		player.AddTemporaryAffect(new AbilityPower(ability, 60));
		player.TakeDamage(50);
		var before = player.CurrentHitpoints;

		new RegenActivity().Run();

		// 60 flat hit points per minute added after the peace multiplier is 1 a second.
		Assert.Equal(before + 1, player.CurrentHitpoints);
	}

	[Fact]
	public void Run_ExpiresTemporaryAffectAfterItsDuration()
	{
		var game = CreateGame(hitpointsPercent: 0, manaPercent: 0, movesPercent: 0);
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		var ability = CreatePotionAbility("potionOfHealing", ModifierType.HitpointsRegenAbsolute2);
		player.AddTemporaryAffect(
			new AbilityPower(ability, 60),
			started: DateTime.UtcNow.AddSeconds(-61));
		player.TakeDamage(50);
		var before = player.CurrentHitpoints;

		new RegenActivity().Run();

		Assert.Empty(player.TemporaryAffects);
		Assert.Equal(before + 1, player.CurrentHitpoints);

		var afterExpiry = player.CurrentHitpoints;
		new RegenActivity().Run();
		Assert.Equal(afterExpiry, player.CurrentHitpoints);
	}

	private static Ability CreatePotionAbility(string id, ModifierType modifier)
	{
		var ability = new Ability
		{
			Id = id,
			Name = id,
			Description = "A replenishing potion.",
			Type = AbilityType.Spell,
			Affects = new AbilityAffects { DurationInSeconds = 60 },
		};
		ability.Affects.Values[modifier] = new Affect(modifier, null);
		return ability;
	}

	[Fact]
	public void Run_RevivesADeadPlayerOverTime()
	{
		var game = CreateGame();
		var player = game.AddPlayerInstance(CreatePlayerDefinition(), game.GetStartingRoom());
		player.TakeDamage(player.CurrentHitpoints);
		Assert.False(player.IsAlive);

		// 120 natural hit points at 5%/min, doubled at peace, is 0.2 per second.
		for (var i = 0; i < 10; i++)
			new RegenActivity().Run();

		Assert.True(player.IsAlive);
	}
}
