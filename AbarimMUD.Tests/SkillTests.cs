using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class SkillTests
{
	private static Room CreateRoom() => new() { Id = 1, Name = "Meadow", Description = "A meadow." };

	public SkillTests()
	{
		// A player's stats (the unarmed attack range) read the game settings.
		var room = CreateRoom();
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

	private static Skill Melee()
	{
		var skill = new Skill
		{
			Id = "melee",
			Name = "Melee",
			Description = "Melee training.",
			Class = new PlayerClass { Id = "warrior" },
		};

		for (var i = 1; i <= 10; i++)
		{
			var level = new SkillLevel
			{
				Modifiers =
				{
					[ModifierType.WeaponAttackBonus] = 15,
					[ModifierType.ArmorClass] = 1,
				},
			};
			if (i == 1 || i == 8)
				level.Modifiers[ModifierType.WeaponAttacksCount] = 1;

			skill.Levels.Add(level);
		}

		return skill;
	}

	private static Player CreateWarrior(params Skill[] skills)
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
			},
		};
		player.MoveTo(CreateRoom());

		foreach (var skill in skills)
			player.Skills.Add(new PlayerSkill(skill, 1));

		return player;
	}

	[Fact]
	public void Skill_Validates()
	{
		Melee().Validate();
	}

	[Fact]
	public void Skill_RejectsMissingLevels()
	{
		var skill = new Skill { Id = "melee", Name = "Melee", Description = "Desc." };

		Assert.Throws<GameDataException>(skill.Validate);
	}

	[Fact]
	public void Skill_RejectsZeroModifier()
	{
		var skill = Melee();
		skill.Levels[0].Modifiers[ModifierType.ArmorClass] = 0;

		Assert.Throws<GameDataException>(skill.Validate);
	}

	[Fact]
	public void SkillLevel_ContributesModifiersToStats()
	{
		var player = CreateWarrior(Melee());
		var sword = new Item
		{
			Id = "ironSword",
			ShortName = "an iron sword",
			Description = "An iron sword.",
			Keywords = { "sword" },
			Type = ItemType.EquipmentWeapon,
			AttackType = AttackType.Slash,
			DamageRange = new ValueRange(4, 6),
		};
		player.Equip(new ItemInstance(sword));

		// Level 1 melee: +1 armor class, +15 weapon attack bonus, +1 weapon attack.
		Assert.Equal(1, player.CreatureStats.ArmorClass);
		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(15, attack.AttackBonus);
		Assert.Equal(2, attack.Count);
	}

	[Fact]
	public void SkillLevels_StackUpToTrainedLevel()
	{
		var skill = Melee();
		var player = CreateWarrior();
		player.Skills.Add(new PlayerSkill(skill, 8));

		// Eight levels: +8 AC, +8 weapon attacks (level 1 and 8).
		var sword = new Item
		{
			Id = "ironAxe",
			ShortName = "an iron axe",
			Description = "An iron axe.",
			Keywords = { "axe" },
			Type = ItemType.EquipmentWeapon,
			AttackType = AttackType.Slash,
			DamageRange = new ValueRange(5, 7),
		};
		player.Equip(new ItemInstance(sword));

		Assert.Equal(8, player.CreatureStats.ArmorClass);
		var attack = Assert.Single(player.CreatureStats.Attacks);
		Assert.Equal(3, attack.Count);   // base 1 + level 1 + level 8
	}

	[Fact]
	public void ChangingSkillLevel_InvalidatesStats()
	{
		var skill = Melee();
		var player = CreateWarrior();
		var trained = new PlayerSkill(skill, 1);
		player.Skills.Add(trained);
		Assert.Equal(1, player.CreatureStats.ArmorClass);

		// Raising the level on the existing entry must refresh the cached stats.
		trained.Level = 5;

		Assert.Equal(5, player.CreatureStats.ArmorClass);
	}

	[Fact]
	public void RemovingSkill_InvalidatesStats()
	{
		var skill = Melee();
		var player = CreateWarrior();
		var trained = new PlayerSkill(skill, 1);
		player.Skills.Add(trained);
		Assert.Equal(1, player.CreatureStats.ArmorClass);

		player.Skills.Remove(trained);

		Assert.Equal(0, player.CreatureStats.ArmorClass);
	}

	[Fact]
	public void KnownAbilities_PowerStacksAcrossReachedLevels()
	{
		var kick = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
		};

		var skill = Melee();
		foreach (var level in skill.Levels)
			level.Abilities[kick] = 2;

		var player = CreateWarrior();
		player.Skills.Add(new PlayerSkill(skill, 4));

		Assert.Equal(8, player.KnownAbilities[kick]);
	}

	[Fact]
	public void KnownAbilities_RefreshWhenSkillsChange()
	{
		var kick = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
		};

		var skill = Melee();
		foreach (var level in skill.Levels)
			level.Abilities[kick] = 2;

		var player = CreateWarrior();
		Assert.Empty(player.KnownAbilities);

		player.Skills.Add(new PlayerSkill(skill, 2));
		Assert.Equal(4, player.KnownAbilities[kick]);

		player.Skills[0].Level = 4;
		Assert.Equal(8, player.KnownAbilities[kick]);

		player.Skills.Clear();
		Assert.Empty(player.KnownAbilities);
	}

	[Fact]
	public void SkillModifiers_RaiseBackstabCount()
	{
		var skill = new Skill
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "Backstab training.",
			Class = new PlayerClass { Id = "rogue" },
			Levels =
			{
				new SkillLevel { Modifiers = { [ModifierType.BackstabCount] = 1 } },
				new SkillLevel(),
				new SkillLevel { Modifiers = { [ModifierType.BackstabCount] = 1 } },
			},
		};

		var player = CreateWarrior();
		player.Skills.Add(new PlayerSkill(skill, 3));

		Assert.Equal(2, player.CreatureStats.BackstabCount);
	}

	[Fact]
	public void PrimeAbilities_AddPowerToKnownAbilities()
	{
		var backstab = new Ability
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "A backstab.",
			Type = AbilityType.Physical,
		};
		var skill = new Skill
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "Backstab training.",
			Class = new PlayerClass { Id = "rogue" },
			Levels =
			{
				new SkillLevel { Abilities = { [backstab] = 2 } },
			},
		};

		var player = CreateWarrior();
		player.Class = new PlayerClass
		{
			Id = "rogue",
			PrimeAbilities = { [backstab] = 1 },
		};
		player.Skills.Add(new PlayerSkill(skill, 1));

		Assert.Equal(3, player.KnownAbilities[backstab]);
	}

	[Fact]
	public void Skills_RecalculateAfterLevelChange()
	{
		var skill = Melee();
		var player = CreateWarrior();
		player.Skills.Add(new PlayerSkill(skill, 1));
		Assert.Equal(1, player.CreatureStats.ArmorClass);

		player.Skills[0].Level = 3;
		player.Level = 2;   // any invalidation trigger

		Assert.Equal(3, player.CreatureStats.ArmorClass);
	}

	private static Skill SkillWithLevels(int count, string classId = "warrior")
	{
		var skill = new Skill
		{
			Id = "skill",
			Name = "Skill",
			Description = "A skill.",
			Class = new PlayerClass { Id = classId },
		};

		for (var i = 0; i < count; i++)
			skill.Levels.Add(new SkillLevel());

		return skill;
	}

	[Fact]
	public void GetRequiredPlayerLevel_DistributesFiveLevels()
	{
		var skill = SkillWithLevels(5);
		var warrior = new PlayerClass { Id = "warrior" };
		var rogue = new PlayerClass { Id = "rogue" };

		var otherClass = Enumerable.Range(1, 5)
			.Select(level => skill.GetRequiredPlayerLevel(level, rogue))
			.ToArray();
		var primaryClass = Enumerable.Range(1, 5)
			.Select(level => skill.GetRequiredPlayerLevel(level, warrior))
			.ToArray();

		Assert.Equal(new[] { 1, 10, 20, 30, 40 }, otherClass);
		Assert.Equal(new[] { 1, 5, 10, 15, 20 }, primaryClass);
	}

	[Fact]
	public void GetRequiredPlayerLevel_SpreadsLongerSkillsFromOneToForty()
	{
		var skill = SkillWithLevels(10);
		var warrior = new PlayerClass { Id = "warrior" };
		var rogue = new PlayerClass { Id = "rogue" };

		var otherClass = Enumerable.Range(1, 10)
			.Select(level => skill.GetRequiredPlayerLevel(level, rogue))
			.ToArray();
		var primaryClass = Enumerable.Range(1, 10)
			.Select(level => skill.GetRequiredPlayerLevel(level, warrior))
			.ToArray();

		Assert.Equal(1, otherClass[0]);
		Assert.Equal(40, otherClass[^1]);
		Assert.Equal(1, primaryClass[0]);
		Assert.Equal(20, primaryClass[^1]);
		Assert.True(otherClass.SequenceEqual(otherClass.OrderBy(level => level)));
		Assert.True(primaryClass.SequenceEqual(primaryClass.OrderBy(level => level)));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(6)]
	public void GetRequiredPlayerLevel_RejectsInvalidSkillLevel(int skillLevel)
	{
		var skill = SkillWithLevels(5);

		Assert.Throws<ArgumentOutOfRangeException>(
			() => skill.GetRequiredPlayerLevel(skillLevel, new PlayerClass { Id = "warrior" }));
	}
}
