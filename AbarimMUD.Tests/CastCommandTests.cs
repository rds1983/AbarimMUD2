using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class CastCommandTests
{
	private static Mobile CreateGuard() => new()
	{
		Id = "guard",
		ShortName = "a guard",
		Description = "A guard.",
		Keywords = { "guard" },
		Level = 1,
		Hitpoints = 100,
		Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
	};

	private static Ability CreateHealAbility(string id = "cureLightWounds", int heal = 20, int manaCost = 10) => new()
	{
		Id = id,
		Name = "Cure Light Wounds",
		Description = "Heals wounds.",
		Type = AbilityType.Spell,
		ManaCost = manaCost,
		HitToUser = "You feel better.",
		HitToRoom = "{user.Name} feels better.",
		InstantEffects =
		{
			new InstantEffect { Type = InstantEffectType.Heal, Power = new ValueRange(heal, heal) },
		},
	};

	private static Ability CreateHolyBoltAbility(int damage, int manaCost = 10) => new()
	{
		Id = "holyBolt",
		Name = "Holy Bolt",
		Description = "Strikes with holy power.",
		Type = AbilityType.Spell,
		Flags = AbilityFlags.Offensive | AbilityFlags.FightSkill,
		ManaCost = manaCost,
		MissToUser = "You miss.",
		MissToRoom = "{user.Name} misses.",
		HitToUser = "You hit for {damage}.",
		HitToRoom = "{user.Name} hits for {damage}.",
		KillToUser = "You kill {target.Name}.",
		KillToRoom = "{user.Name} kills {target.Name}.",
		InstantEffects =
		{
			new InstantEffect { Type = InstantEffectType.HolyDamage, Power = new ValueRange(damage, damage) },
		},
	};

	private static Ability CreateBuffAbility() => new()
	{
		Id = "accuracy",
		Name = "Accuracy",
		Description = "Improves accuracy.",
		Type = AbilityType.Spell,
		ManaCost = 10,
		HitToUser = "Your accuracy improves.",
		HitToRoom = "{user.Name}'s accuracy improves.",
		Affects = new AbilityAffects
		{
			DurationInSeconds = 60,
			Values = { [ModifierType.AttackBonus] = new Affect(ModifierType.AttackBonus, null) },
		},
	};

	private static (Game Game, Player Player, MobileInstance? Guard) CreateWorld(
		Ability ability,
		int abilityPower = 0,
		int healBonus = 0,
		int spellBonus = 0,
		bool withGuard = false,
		int guardHitpoints = 100,
		long guardGold = 0,
		Item? guardLoot = null,
		IEnumerable<Ability>? additionalAbilities = null)
	{
		var abilities = new List<Ability> { ability };
		if (additionalAbilities is not null)
			abilities.AddRange(additionalAbilities);

		var room = new Room { Id = 1, Name = "Hall", Description = "A hall." };
		var guard = CreateGuard();
		guard.Hitpoints = guardHitpoints;
		guard.Gold = guardGold;
		if (guardLoot is not null)
			guard.Loot.Add(new LootEntry { Item = guardLoot, Percentage = 100 });
		if (withGuard)
			room.AddMobileSpawn(guard.Id);

		var cleric = new PlayerClass
		{
			Id = "cleric",
			Name = "Cleric",
			Description = "A cleric.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		};
		if (healBonus != 0)
			cleric.PrimeModifiers[ModifierType.HealBonus] = healBonus;
		if (spellBonus != 0)
			cleric.PrimeModifiers[ModifierType.SpellBonus] = spellBonus;

		var restoration = new Skill
		{
			Id = "restoration",
			Name = "Restoration",
			Description = "Healing arts.",
			Class = new PlayerClass { Id = "cleric" },
		};
		var skillLevel = new SkillLevel();
		foreach (var known in abilities)
			skillLevel.Abilities[new Ability { Id = known.Id }] = abilityPower;
		restoration.Levels.Add(skillLevel);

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
			mobiles: new[] { guard },
			items: guardLoot is null ? Array.Empty<Item>() : new[] { guardLoot },
			playerClasses: new[] { cleric },
			skills: new[] { restoration },
			abilities: abilities,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		GameContext.Game = game;

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["cleric"],
		};
		game.AddPlayerInstance(player, room);
		player.Skills.Add(new PlayerSkill(game.Skills["restoration"], 1));

		return (game, player, game.MobileInstances.FirstOrDefault());
	}

	private static (CommandContext Context, List<string> Output) CreateContext(
		Player player,
		string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			player,
			"cast",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		return (context, output);
	}

	[Fact]
	public void CastCommand_HealsWoundedPlayerAndSpendsMana()
	{
		var ability = CreateHealAbility();
		var (_, player, _) = CreateWorld(ability);
		player.TakeDamage(60);
		var (context, output) = CreateContext(player, "'cureLightWounds'");

		new CastCommand().Execute(context);

		Assert.Equal(60, player.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void CastCommand_HealsMoreWithHealBonus()
	{
		var ability = CreateHealAbility();
		var (_, player, _) = CreateWorld(ability, healBonus: 50);
		player.TakeDamage(60);
		var (context, _) = CreateContext(player, "'Cure Light Wounds'");

		new CastCommand().Execute(context);

		// 20 healed increased by 50% is 30.
		Assert.Equal(70, player.CurrentHitpoints);
	}

	[Fact]
	public void CastCommand_AppliesBuffAsTemporaryAffect()
	{
		var ability = CreateBuffAbility();
		var (_, player, _) = CreateWorld(ability, abilityPower: 10);
		var (context, _) = CreateContext(player, "'accuracy'");

		new CastCommand().Execute(context);

		var affect = Assert.Single(player.TemporaryAffects).Value;
		Assert.Same(ability, affect.AbilityPower.Ability);
		Assert.Equal(10, affect.AbilityPower.Power);
		Assert.Equal(10, player.CreatureStats.Attacks[0].AttackBonus);
		Assert.Equal(90, player.CurrentMana);
	}

	[Fact]
	public void CastCommand_DamagesTargetWithOffensiveSpell()
	{
		var ability = CreateHolyBoltAbility(damage: 10);
		var (game, player, guard) = CreateWorld(ability, spellBonus: 50, withGuard: true);
		Assert.NotNull(guard);
		var (context, output) = CreateContext(player, "'Holy Bolt' guard");

		new CastCommand().Execute(context);

		// 10 damage increased by 50% is 15.
		Assert.Equal(85, guard!.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void PlayerUtilityActivity_CastsChosenSpell()
	{
		var ability = CreateHolyBoltAbility(damage: 10);
		var (game, player, guard) = CreateWorld(ability, withGuard: true);
		Assert.NotNull(guard);
		player.FightSkill = game.Abilities["holyBolt"];
		game.StartFight(player, guard);

		new PlayerUtilityActivity().Run();

		Assert.Equal(90, guard!.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
	}

	[Fact]
	public void CastCommand_KillsTargetWithOffensiveSpell()
	{
		var ability = CreateHolyBoltAbility(damage: 10);
		var (game, player, guard) = CreateWorld(ability, withGuard: true, guardHitpoints: 5);
		Assert.NotNull(guard);
		var (context, _) = CreateContext(player, "'holyBolt' guard");

		new CastCommand().Execute(context);

		Assert.False(guard!.IsAlive);
		Assert.Empty(game.MobileInstances);
		Assert.Empty(game.Fights);
		Assert.True(player.Experience > 0);
	}

	[Fact]
	public void CastCommand_KillReportsLootAndGoldToOtherPlayers()
	{
		var ability = CreateHolyBoltAbility(damage: 10);
		var loot = new Item
		{
			Id = "guardToken",
			ShortName = "a guard token",
			Description = "A token.",
			Keywords = { "token" },
		};
		var (game, player, guard) = CreateWorld(
			ability,
			withGuard: true,
			guardHitpoints: 5,
			guardGold: 25,
			guardLoot: loot);
		Assert.NotNull(guard);
		var observer = new Player
		{
			Name = "Observer",
			Account = new Account { Name = "obs" },
			Class = game.PlayerClasses["cleric"],
		};
		game.AddPlayerInstance(observer, player.CurrentRoom!);
		var observerOutput = new StringWriter();
		observer.Session = new GameSession(
			new TextConnection(new StringReader(""), observerOutput));
		var (context, _) = CreateContext(player, "'holyBolt' guard");

		new CastCommand().Execute(context);

		Assert.NotEmpty(observerOutput.ToString());
		Assert.Equal(25, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(loot)));
	}

	[Fact]
	public void CastCommand_MatchesPartialQuotedSpellName()
	{
		var ability = CreateHealAbility();
		var (_, player, _) = CreateWorld(ability);
		player.TakeDamage(60);
		var (context, _) = CreateContext(player, "'cure l'");

		new CastCommand().Execute(context);

		Assert.Equal(60, player.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
	}

	[Fact]
	public void CastCommand_MatchesPartialUnquotedSpellNameWithTarget()
	{
		var ability = CreateHolyBoltAbility(damage: 10);
		var (_, player, guard) = CreateWorld(ability, withGuard: true);
		Assert.NotNull(guard);
		var (context, _) = CreateContext(player, "'holy b' guard");

		new CastCommand().Execute(context);

		Assert.Equal(90, guard!.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
	}

	[Fact]
	public void CastCommand_RequiresQuotedSpellName()
	{
		var ability = CreateHealAbility();
		var (_, player, _) = CreateWorld(ability);
		player.TakeDamage(60);
		var (context, output) = CreateContext(player, "cureLightWounds");

		new CastCommand().Execute(context);

		Assert.Equal(40, player.CurrentHitpoints);
		Assert.Equal(100, player.CurrentMana);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void CastCommand_ReportsAmbiguousPartialSpellName()
	{
		var light = CreateHealAbility();
		var serious = CreateHealAbility(id: "cureSeriousWounds");
		serious.Name = "Cure Serious Wounds";
		var (_, player, _) = CreateWorld(light, additionalAbilities: new[] { serious });
		player.TakeDamage(60);
		var (context, output) = CreateContext(player, "'cure'");

		new CastCommand().Execute(context);

		Assert.Equal(40, player.CurrentHitpoints);
		Assert.Equal(100, player.CurrentMana);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void CastCommand_RejectsSpellWithoutEnoughMana()
	{
		var ability = CreateHealAbility(manaCost: 200);
		var (_, player, _) = CreateWorld(ability);
		player.TakeDamage(60);
		var (context, output) = CreateContext(player, "'cureLightWounds'");

		new CastCommand().Execute(context);

		Assert.Equal(40, player.CurrentHitpoints);
		Assert.Equal(100, player.CurrentMana);
		Assert.NotEmpty(output);
	}
}
