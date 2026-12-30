using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class AbilityLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-ability-tests-" + Guid.NewGuid().ToString("N"));

	public AbilityLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "abilities", "physical"));
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "abilities", "spells"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteAbility(string folder, string fileName, string body) =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "abilities", folder, fileName),
			body);

	private static string AbilityJson(
		string id,
		string type,
		int manaCost = 0,
		int mvCost = 0) =>
		$$"""
		{
		  "id": "{{id}}",
		  "name": "{{id}}",
		  "description": "An ability.",
		  "type": "{{type}}",
		  "manaCost": {{manaCost}},
		  "mvCost": {{mvCost}}
		}
		""";

	[Fact]
	public void Load_ReadsPhysicalAbilitiesAndSpells()
	{
		WriteAbility("physical", "kick.json", AbilityJson("kick", "physical", mvCost: 5));
		WriteAbility("spells", "fireball.json", AbilityJson("fireball", "spell", manaCost: 12));

		var abilities = new AbilityLoader(_dataDirectory).Load();

		Assert.Equal(2, abilities.Count);

		var kick = abilities.Single(a => a.Id == "kick");
		Assert.Equal(AbilityType.Physical, kick.Type);
		Assert.Equal(5, kick.MvCost);

		var fireball = abilities.Single(a => a.Id == "fireball");
		Assert.Equal(AbilityType.Spell, fireball.Type);
		Assert.Equal(12, fireball.ManaCost);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFoldersAreMissing()
	{
		var empty = Path.Combine(Path.GetTempPath(), "abarim-ability-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new AbilityLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsFileNameNotMatchingId()
	{
		WriteAbility("physical", "wrong.json", AbilityJson("kick", "physical"));

		Assert.Throws<GameDataException>(() => new AbilityLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsTypeMismatchingTheFolder()
	{
		WriteAbility("physical", "kick.json", AbilityJson("kick", "spell"));

		Assert.Throws<GameDataException>(() => new AbilityLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsDuplicateIdsAcrossFolders()
	{
		WriteAbility("physical", "strike.json", AbilityJson("strike", "physical"));
		WriteAbility("spells", "strike.json", AbilityJson("strike", "spell"));

		Assert.Throws<GameDataException>(() => new AbilityLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ReadsAbilityFlags()
	{
		WriteAbility("physical", "kick.json", """
			{
			  "id": "kick",
			  "name": "Kick",
			  "description": "A kick.",
			  "type": "physical",
			  "flags": "offensive, fightSkill",
			  "commandLagInMs": 3000,
			  "missToUser": "You miss {target.Name}.",
			  "missToRoom": "{user.Name} misses {target.Name}.",
			  "hitToUser": "You hit {target.Name} for {damage}.",
			  "hitToRoom": "{user.Name} hits {target.Name} for {damage}.",
			  "killToUser": "You kill {target.Name}.",
			  "killToRoom": "{user.Name} kills {target.Name}."
			}
			""");

		var ability = Assert.Single(new AbilityLoader(_dataDirectory).Load());

		Assert.Equal(AbilityFlags.Offensive | AbilityFlags.FightSkill, ability.Flags);
		Assert.Equal(3000, ability.CommandLagInMs);
	}

	[Fact]
	public void Ability_RejectsUnknownFlags()
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			Flags = (AbilityFlags)32,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Ability_RejectsOffensiveAbilityWithoutMessages()
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			Flags = AbilityFlags.Offensive,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Ability_RejectsNegativeCommandLag()
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			CommandLagInMs = -1,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Theory]
	[InlineData(-1, 0)]
	[InlineData(0, -1)]
	public void Ability_RejectsNegativeCosts(int manaCost, int mvCost)
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			ManaCost = manaCost,
			MvCost = mvCost,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Load_ReadsAbilitySpecialAndMessages()
	{
		WriteAbility("spells", "recall.json", """
			{
			  "id": "recall",
			  "name": "Recall",
			  "description": "Returns you home.",
			  "type": "spell",
			  "manaCost": 35,
			  "hitToUser": "You recall.",
			  "hitToRoom": "{user.Name} recalls.",
			  "arrivalToRoom": "{user.Name} arrives.",
			  "special": "recall"
			}
			""");

		var ability = Assert.Single(new AbilityLoader(_dataDirectory).Load());

		Assert.Equal(SpecialAbility.Recall, ability.Special);
		Assert.Equal("You recall.", ability.HitToUser);
		Assert.Equal("{user.Name} recalls.", ability.HitToRoom);
		Assert.Equal("{user.Name} arrives.", ability.ArrivalToRoom);
	}

	[Fact]
	public void Ability_RejectsRecallWithoutMessages()
	{
		var ability = new Ability
		{
			Id = "recall",
			Name = "Recall",
			Description = "Returns you home.",
			Type = AbilityType.Spell,
			Special = SpecialAbility.Recall,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Ability_RejectsUnknownSpecial()
	{
		var ability = new Ability
		{
			Id = "recall",
			Name = "Recall",
			Description = "Returns you home.",
			Type = AbilityType.Spell,
			Special = (SpecialAbility)99,
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Load_ReadsAbilityAffects()
	{
		WriteAbility("spells", "potionOfHealing.json", """
			{
			  "id": "potionOfHealing",
			  "name": "potion of healing",
			  "description": "A healing potion.",
			  "type": "spell",
			  "affects": {
			    "values": { "hitpointsRegenAbsolute2": "power" },
			    "durationInSeconds": 60
			  }
			}
			""");

		var ability = Assert.Single(new AbilityLoader(_dataDirectory).Load());

		Assert.NotNull(ability.Affects);
		Assert.Equal(60, ability.Affects.DurationInSeconds);
		Assert.True(ability.Affects.Values.TryGetValue(
			ModifierType.HitpointsRegenAbsolute2, out var affect));
		Assert.Equal(ModifierType.HitpointsRegenAbsolute2, affect!.Type);
		Assert.Null(affect.Value);
	}

	[Fact]
	public void Load_ReadsInstantEffectsAndDeactivatedMessage()
	{
		WriteAbility("spells", "cureLightWounds.json", """
			{
			  "id": "cureLightWounds",
			  "name": "Cure Light Wounds",
			  "description": "Heals wounds.",
			  "type": "spell",
			  "deactivatedToUser": "Your blessing fades.",
			  "instantEffects": [
			    { "type": "heal", "power": "20-30" }
			  ]
			}
			""");

		var ability = Assert.Single(new AbilityLoader(_dataDirectory).Load());

		Assert.Equal("Your blessing fades.", ability.DeactivatedToUser);
		var effect = Assert.Single(ability.InstantEffects);
		Assert.Equal(InstantEffectType.Heal, effect.Type);
		Assert.Equal(new ValueRange(20, 30), effect.Power);
	}

	[Fact]
	public void Ability_RejectsInvalidInstantEffect()
	{
		var ability = new Ability
		{
			Id = "cureLightWounds",
			Name = "Cure Light Wounds",
			Description = "Heals wounds.",
			Type = AbilityType.Spell,
			InstantEffects =
			{
				new InstantEffect { Type = InstantEffectType.Heal, Power = new ValueRange(30, 20) },
			},
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	[Fact]
	public void Load_ReadsNumericAffectValues()
	{
		WriteAbility("spells", "armor.json", """
			{
			  "id": "armor",
			  "name": "armor",
			  "description": "An armour spell.",
			  "type": "spell",
			  "affects": {
			    "values": { "armorClass": 10 },
			    "durationInSeconds": 30
			  }
			}
			""");

		var ability = Assert.Single(new AbilityLoader(_dataDirectory).Load());

		Assert.Equal(30, ability.Affects!.DurationInSeconds);
		Assert.Equal(10, ability.Affects.Values[ModifierType.ArmorClass].Value);
	}

	[Theory]
	[InlineData(0, null)]
	[InlineData(60, 0)]
	public void Ability_RejectsInvalidAffects(int duration, int? value)
	{
		var ability = new Ability
		{
			Id = "potionOfHealing",
			Name = "potion of healing",
			Description = "A potion.",
			Type = AbilityType.Spell,
			Affects = new AbilityAffects
			{
				DurationInSeconds = duration,
				Values =
				{
					[ModifierType.HitpointsRegenAbsolute2] =
						new Affect(ModifierType.HitpointsRegenAbsolute2, value),
				},
			},
		};

		Assert.Throws<GameDataException>(ability.Validate);
	}

	private static Game CreateGame(
		IEnumerable<Ability>? abilities = null,
		IEnumerable<Skill>? skills = null,
		IEnumerable<Item>? items = null) =>
		new(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { new Room { Id = 1, Name = "Room", Description = "A room." } },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[]
			{
				new PlayerClass
				{
					Id = "warrior",
					Name = "Warrior",
					Description = "A fighter.",
					StartingHitpoints = 100,
					StartingMana = 100,
					StartingMoves = 100,
				},
			},
			skills: skills,
			abilities: abilities,
			items: items,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

	private static Skill SkillGranting(string abilityId, int power) => new()
	{
		Id = "melee",
		Name = "Melee",
		Description = "Melee training.",
		Class = new PlayerClass { Id = "warrior" },
		Levels =
		{
			new SkillLevel
			{
				Abilities = { [new Ability { Id = abilityId }] = power },
			},
		},
	};

	[Fact]
	public void Game_ExposesLoadedAbilities()
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			MvCost = 5,
		};

		var game = CreateGame(abilities: new[] { ability });

		Assert.True(game.TryGetAbility("KICK", out var found));
		Assert.Same(ability, found);
		Assert.Single(game.Abilities);
	}

	[Fact]
	public void Game_ResolvesSkillAbilityReferences()
	{
		var ability = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
		};
		var skill = SkillGranting("kick", 2);

		CreateGame(abilities: new[] { ability }, skills: new[] { skill });

		Assert.Single(skill.Levels[0].Abilities);
		Assert.Equal(2, skill.Levels[0].Abilities[ability]);
	}

	[Fact]
	public void Game_RejectsSkillReferencingUnknownAbility()
	{
		var skill = SkillGranting("kick", 2);

		Assert.Throws<GameDataException>(() => CreateGame(skills: new[] { skill }));
	}

	[Fact]
	public void Game_ResolvesItemAbilityReferences()
	{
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
		var potion = new Item
		{
			Id = "novicePotionOfHealing",
			ShortName = "a novice potion of healing",
			Description = "A potion.",
			Keywords = { "potion", "healing" },
			Type = ItemType.Potion,
			Ability = new AbilityPower
			{
				Ability = new Ability { Id = "potionOfHealing" },
				Power = 60,
			},
		};

		CreateGame(abilities: new[] { ability }, items: new[] { potion });

		Assert.Same(ability, potion.Ability.Ability);
		Assert.Equal(60, potion.Ability.Power);
	}

	[Fact]
	public void Game_RejectsItemReferencingUnknownAbility()
	{
		var potion = new Item
		{
			Id = "novicePotionOfHealing",
			ShortName = "a novice potion of healing",
			Description = "A potion.",
			Keywords = { "potion" },
			Type = ItemType.Potion,
			Ability = new AbilityPower
			{
				Ability = new Ability { Id = "missing" },
				Power = 60,
			},
		};

		Assert.Throws<GameDataException>(
			() => CreateGame(abilities: Array.Empty<Ability>(), items: new[] { potion }));
	}
}
