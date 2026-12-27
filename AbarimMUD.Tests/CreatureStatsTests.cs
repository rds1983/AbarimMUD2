using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class CreatureStatsTests
{
	public CreatureStatsTests()
	{
		// Player stats (the unarmed attack range) read the game settings.
		GameContext.Game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { CreateRoom() },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
	}

	private static Room CreateRoom() => new() { Id = 1, Name = "Meadow", Description = "A meadow." };

	private static Item CreateItem(
		ItemType type,
		Dictionary<ModifierType, int>? wornAffects = null) => new()
	{
		Id = "item" + type,
		ShortName = "an item",
		Description = "An item.",
		Keywords = { "item" },
		Type = type,
		WornAffects = wornAffects ?? new(),
	};

	private static Player CreateWarrior()
	{
		var player = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass
			{
				Id = "warrior",
				StartingHitpoints = 100,
				StartingMana = 50,
				StartingMoves = 60,
				HitpointsPerLevel = 10,
				ManaPerLevel = 5,
				MovesPerLevel = 6,
			},
		};
		player.MoveTo(CreateRoom());
		return player;
	}

	[Fact]
	public void Stats_UseNaturalValuesWithNoEquipment()
	{
		var player = CreateWarrior();
		var stats = player.CreatureStats;

		Assert.Equal(100, stats.NaturalHitpoints);
		Assert.Equal(50, stats.NaturalMana);
		Assert.Equal(60, stats.NaturalMoves);
		Assert.Equal(100, stats.MaxHitpoints);
		Assert.Equal(50, stats.MaxMana);
		Assert.Equal(60, stats.MaxMoves);
		Assert.Equal(0, stats.ArmorClass);
		// Unarmed, the player still has a basic martial-arts strike.
		Assert.Single(stats.Attacks);
		Assert.Equal(AttackType.Punch, stats.Attacks[0].AttackType);
	}

	[Fact]
	public void Stats_IncludeWornEnchantmentAffects()
	{
		var player = CreateWarrior();
		var helm = new ItemInstance(CreateItem(
			ItemType.EquipmentHead,
			new Dictionary<ModifierType, int> { [ModifierType.ArmorClass] = 2 }))
		{
			Enchantment = new Enchantment
			{
				Id = "health",
				Affects =
				{
					[ModifierType.Hitpoints] = 5,
					[ModifierType.AttackBonus] = 3,
				},
			},
		};
		player.Equip(helm);
		var stats = player.CreatureStats;

		Assert.Equal(105, stats.MaxHitpoints);
		Assert.Equal(2, stats.ArmorClass);
		Assert.Equal(3, stats.Attacks[0].AttackBonus);
	}

	[Fact]
	public void Stats_IncludeWornAffects()
	{
		var player = CreateWarrior();
		var helm = new ItemInstance(CreateItem(
			ItemType.EquipmentHead,
			wornAffects: new() { [ModifierType.ArmorClass] = 5, [ModifierType.Hitpoints] = 30 }));

		player.Equip(helm);

		var stats = player.CreatureStats;
		Assert.Equal(100, stats.NaturalHitpoints);
		Assert.Equal(130, stats.MaxHitpoints);
		Assert.Equal(5, stats.ArmorClass);
	}

	[Fact]
	public void Stats_IncludePrimeModifiers()
	{
		var player = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass
			{
				Id = "warrior",
				StartingHitpoints = 100,
				StartingMana = 50,
				StartingMoves = 60,
				PrimeModifiers =
				{
					[ModifierType.ArmorClass] = 10,
					[ModifierType.Damage] = 1,
					[ModifierType.ManaRegenAbsolute] = 2,
				},
			},
		};
		player.MoveTo(CreateRoom());

		var stats = player.CreatureStats;

		Assert.Equal(10, stats.ArmorClass);
		Assert.Equal(2, stats.ManaRegenAbsolute);
		// The generic +1 damage applies to the unarmed 1-4 strike.
		var attack = Assert.Single(stats.Attacks);
		Assert.Equal(2, attack.MinimumDamage);
		Assert.Equal(5, attack.MaximumDamage);
	}

	[Fact]
	public void MartialArtsMinMaxModifiers_UseTheLargerValue()
	{
		var player = CreateWarrior();
		var gloves = new ItemInstance(CreateItem(
			ItemType.EquipmentHands,
			wornAffects: new()
			{
				[ModifierType.MartialArtsMinimumDamage] = 3,
				[ModifierType.MartialArtsMaximumDamage] = 7,
			}));

		player.Equip(gloves);

		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(3, attack.MinimumDamage);
		Assert.Equal(7, attack.MaximumDamage);
	}

	[Fact]
	public void MartialArtsMinMaxModifiers_TakeTheSingleLargestValueNotTheSum()
	{
		var player = CreateWarrior();
		var gloves = new ItemInstance(CreateItem(
			ItemType.EquipmentHands,
			wornAffects: new()
			{
				[ModifierType.MartialArtsMinimumDamage] = 3,
				[ModifierType.MartialArtsMaximumDamage] = 7,
			}));
		var ring = new ItemInstance(CreateItem(
			ItemType.EquipmentFinger,
			wornAffects: new()
			{
				[ModifierType.MartialArtsMinimumDamage] = 5,
				[ModifierType.MartialArtsMaximumDamage] = 4,
			}));

		player.Equip(gloves);
		player.Equip(ring);

		var attack = Assert.Single(player.CreatureStats.Attacks);
		// 5 (the larger min) rather than 3+5=8; the max stays the larger of 7 and 4.
		Assert.Equal(5, attack.MinimumDamage);
		Assert.Equal(7, attack.MaximumDamage);
	}

	[Fact]
	public void MartialArtsMinMaxModifiers_DoNotLowerTheBaseRange()
	{
		var player = CreateWarrior();
		var gloves = new ItemInstance(CreateItem(
			ItemType.EquipmentHands,
			wornAffects: new()
			{
				[ModifierType.MartialArtsMinimumDamage] = 1,
				[ModifierType.MartialArtsMaximumDamage] = 2,
			}));

		player.Equip(gloves);

		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(1, attack.MinimumDamage);
		Assert.Equal(4, attack.MaximumDamage);
	}

	[Fact]
	public void Stats_RecalculateAfterWearingAndRemoving()
	{
		var player = CreateWarrior();
		var helm = new ItemInstance(CreateItem(
			ItemType.EquipmentHead,
			wornAffects: new() { [ModifierType.ArmorClass] = 5 }));

		// Read once to populate the cache, then change equipment.
		Assert.Equal(0, player.CreatureStats.ArmorClass);

		player.Equip(helm);
		Assert.Equal(5, player.CreatureStats.ArmorClass);

		var removed = player.Remove(ItemType.EquipmentHead);
		Assert.Same(helm, removed);
		Assert.Equal(0, player.CreatureStats.ArmorClass);
	}

	[Fact]
	public void Stats_RecalculateAfterLevelChange()
	{
		var player = CreateWarrior();
		Assert.Equal(100, player.CreatureStats.NaturalHitpoints);
		Assert.Equal(100, player.CreatureStats.MaxHitpoints);

		player.Level = 3;

		Assert.Equal(120, player.CreatureStats.NaturalHitpoints);
		Assert.Equal(120, player.CreatureStats.MaxHitpoints);
	}

	[Fact]
	public void Unarmed_PlayerHasOneAttackForOneToFourDamage()
	{
		var player = CreateWarrior();

		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(AttackType.Punch, attack.AttackType);
		Assert.Equal(1, attack.MinimumDamage);
		Assert.Equal(4, attack.MaximumDamage);
		Assert.Equal(1, attack.Count);
	}

	[Fact]
	public void AttacksCount_RaisesTheNumberOfAttacks()
	{
		var player = CreateWarrior();
		var ring = new ItemInstance(new Item
		{
			Id = "ring",
			ShortName = "a ring",
			Description = "A ring.",
			Keywords = { "ring" },
			Type = ItemType.EquipmentFinger,
			WornAffects = { [ModifierType.AttacksCount] = 2 },
		});

		player.Equip(ring);

		Assert.Equal(3, Assert.Single(player.CreatureStats.Attacks).Count);
	}

	[Fact]
	public void Stats_IncludeTemporaryAffectsAndRecalculateWhenRemoved()
	{
		var player = CreateWarrior();
		var ability = new Ability
		{
			Id = "potionOfHealing",
			Name = "potion of healing",
			Description = "A potion.",
			Type = AbilityType.Spell,
			Affects = new AbilityAffects
			{
				DurationInSeconds = 60,
				Values =
				{
					[ModifierType.HitpointsRegenAbsolute2] =
						new Affect(ModifierType.HitpointsRegenAbsolute2, null),
				},
			},
		};

		Assert.Equal(0, player.CreatureStats.HitpointsRegenAbsolute2);
		player.AddTemporaryAffect(new AbilityPower(ability, 60));
		Assert.Equal(60, player.CreatureStats.HitpointsRegenAbsolute2);

		Assert.True(player.RemoveTemporaryAffect("potionOfHealing"));
		Assert.Equal(0, player.CreatureStats.HitpointsRegenAbsolute2);
	}

	[Fact]
	public void Stats_BuildAnAttackFromTheWornWeapon()
	{
		var player = CreateWarrior();
		var sword = new Item
		{
			Id = "ironSword",
			ShortName = "an iron sword",
			Description = "An iron sword.",
			Keywords = { "sword" },
			Type = ItemType.EquipmentWeapon,
			AttackType = AttackType.Slash,
			DamageRange = new ValueRange(3, 7),
			WornAffects = { [ModifierType.AttackBonus] = 2, [ModifierType.Damage] = 1 },
		};

		player.Equip(new ItemInstance(sword));

		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(AttackType.Slash, attack.AttackType);
		Assert.Equal(2, attack.AttackBonus);
		Assert.Equal(4, attack.MinimumDamage);
		Assert.Equal(8, attack.MaximumDamage);
	}
}
