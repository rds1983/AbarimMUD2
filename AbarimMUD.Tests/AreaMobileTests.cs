using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class AreaMobileTests
{
	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		LongName = "a gray wolf growls at you.",
		Description = "A wolf.",
		Keywords = { "wolf", "gray" },
		Level = 3,
		Experience = 500,
		Gold = 50,
		Hitpoints = 50,
		ArmorClass = 1,
		DamageReduction = 5,
		Attacks =
		{
			new Attack { AttackType = AttackType.Bite, AttackBonus = 10, MinimumDamage = 2, MaximumDamage = 4, Count = 2 },
		},
	};

	private static Room CreateRoom(int id = 1) => new()
	{
		Id = id,
		Name = "Meadow",
		Description = "A meadow.",
	};

	private static Area CreateArea(params AreaMobile[] mobiles) => new()
	{
		Name = "Area",
		Description = "Desc",
		IdRange = new IdRange(1, 50),
		RepopPeriodMinutes = 5,
		Rooms = { CreateRoom() },
		Mobiles = new List<AreaMobile>(mobiles),
	};

	[Fact]
	public void Resolve_InheritsStatsAndOverridesAppearanceOnly()
	{
		var baseWolf = CreateWolf();
		var areaMobile = new AreaMobile
		{
			Id = 7,
			Mobile = baseWolf,
			ShortNameOverride = "the old gray wolf",
			DescriptionOverride = "An ancient wolf.",
			KeywordsOverride = new List<string> { "old", "wolf" },
			AttackTypeOverride = AttackType.Claw,
		};

		IMobile definition = areaMobile;

		// Overridden appearance.
		Assert.Equal("the old gray wolf", definition.ShortName);
		Assert.Equal("An ancient wolf.", definition.Description);
		Assert.Equal(new[] { "old", "wolf" }, definition.Keywords);
		// Inherited appearance and every stat.
		Assert.Equal(baseWolf.LongName, definition.LongName);
		Assert.Equal(baseWolf.Level, definition.Level);
		Assert.Equal(baseWolf.Experience, definition.Experience);
		Assert.Equal(baseWolf.Gold, definition.Gold);
		Assert.Equal(baseWolf.Hitpoints, definition.Hitpoints);
		Assert.Equal(baseWolf.ArmorClass, definition.ArmorClass);
		Assert.Equal(baseWolf.DamageReduction, definition.DamageReduction);
		// The attack-type override applies to every attack, and base counts survive.
		var attack = Assert.Single(definition.Attacks);
		Assert.Equal(AttackType.Claw, attack.AttackType);
		Assert.Equal(2, attack.Count);
		Assert.Equal(baseWolf.Attacks[0].MinimumDamage, attack.MinimumDamage);
	}

	[Fact]
	public void Resolve_CalculatesXpAwardFromBaseWhenExperienceIsNull()
	{
		var baseWolf = CreateWolf();
		baseWolf.Experience = null;
		IMobile definition = new AreaMobile { Id = 7, Mobile = baseWolf };

		Assert.Null(definition.Experience);
		Assert.Equal(baseWolf.CalculateXpAward(), definition.CalculateXpAward());
	}

	[Fact]
	public void Resolve_WithoutOverridesEqualsBase()
	{
		var baseWolf = CreateWolf();
		IMobile definition = new AreaMobile { Id = 7, Mobile = baseWolf };

		Assert.Equal(baseWolf.ShortName, definition.ShortName);
		Assert.Equal(baseWolf.Description, definition.Description);
		Assert.Equal(baseWolf.Keywords, definition.Keywords);
		Assert.Equal(baseWolf.Attacks[0].AttackType, definition.Attacks[0].AttackType);
	}

	[Fact]
	public void Resolve_OverridesSex()
	{
		var baseWolf = CreateWolf();
		IMobile female = new AreaMobile { Id = 7, Mobile = baseWolf, SexOverride = Sex.Female };

		Assert.Equal(Sex.Female, female.Sex);
		Assert.Equal(baseWolf.Sex, ((IMobile)new AreaMobile { Id = 8, Mobile = baseWolf }).Sex);
	}

	[Fact]
	public void Resolve_OverridesFlags()
	{
		var baseWolf = CreateWolf();
		IMobile inherited = new AreaMobile { Id = 7, Mobile = baseWolf };
		IMobile sentinel = new AreaMobile
		{
			Id = 8,
			Mobile = baseWolf,
			FlagsOverride = MobileFlags.Sentinel,
		};

		Assert.Equal(MobileFlags.None, inherited.Flags);
		Assert.Equal(MobileFlags.Sentinel, sentinel.Flags);

		baseWolf.Flags = MobileFlags.Sentinel;
		IMobile cleared = new AreaMobile { Id = 9, Mobile = baseWolf, FlagsOverride = MobileFlags.None };
		Assert.Equal(MobileFlags.None, cleared.Flags);
	}

	[Fact]
	public void Resolve_OverridesAggroType()
	{
		var baseWolf = CreateWolf();
		baseWolf.AggroType = AggroType.Protective;
		IMobile inherited = new AreaMobile { Id = 7, Mobile = baseWolf };
		IMobile none = new AreaMobile
		{
			Id = 8,
			Mobile = baseWolf,
			AggroTypeOverride = AggroType.None,
		};
		IMobile aggro = new AreaMobile
		{
			Id = 9,
			Mobile = baseWolf,
			AggroTypeOverride = AggroType.Aggro,
		};

		Assert.Equal(AggroType.Protective, inherited.AggroType);
		Assert.Equal(AggroType.None, none.AggroType);
		Assert.Equal(AggroType.Aggro, aggro.AggroType);
	}

	[Fact]
	public void Area_RejectsAreaMobileOutsideIdRange()
	{
		var area = CreateArea(new AreaMobile { Id = 100, Mobile = new Mobile { Id = "grayWolf" } });

		Assert.Throws<GameDataException>(area.Validate);
	}

	[Fact]
	public void Area_RejectsDuplicateAreaMobileId()
	{
		var area = CreateArea(
			new AreaMobile { Id = 5, Mobile = new Mobile { Id = "grayWolf" } },
			new AreaMobile { Id = 5, Mobile = new Mobile { Id = "grayWolf" } });

		Assert.Throws<GameDataException>(area.Validate);
	}

	[Fact]
	public void Resolve_OverridesLootOrInheritsIt()
	{
		var heart = new Item
		{
			Id = "rabbitHeart",
			ShortName = "a rabbit heart",
			Description = "A heart.",
			Keywords = { "heart" },
			Type = ItemType.AlchemicalComponent,
		};
		var skin = new Item
		{
			Id = "leatherSkin",
			ShortName = "a leather skin",
			Description = "A skin.",
			Keywords = { "skin" },
			Type = ItemType.CraftingMaterial,
		};
		var baseWolf = CreateWolf();
		baseWolf.Loot.Add(new LootEntry { Item = heart, Percentage = 100 });
		var overrideLoot = new List<LootEntry>
		{
			new() { Item = skin, Percentage = 75 },
		};

		IMobile inherited = new AreaMobile { Id = 7, Mobile = baseWolf };
		IMobile overridden = new AreaMobile { Id = 8, Mobile = baseWolf, LootOverride = overrideLoot };
		IMobile cleared = new AreaMobile { Id = 9, Mobile = baseWolf, LootOverride = new List<LootEntry>() };

		Assert.Same(heart, Assert.Single(inherited.Loot).Item);
		var overriddenEntry = Assert.Single(overridden.Loot);
		Assert.Same(skin, overriddenEntry.Item);
		Assert.Equal(75, overriddenEntry.Percentage);
		Assert.Empty(cleared.Loot);
	}

	[Fact]
	public void Game_ResolvesAreaMobileLootOverrideItems()
	{
		var heart = new Item
		{
			Id = "rabbitHeart",
			ShortName = "a rabbit heart",
			Description = "A heart.",
			Keywords = { "heart" },
			Type = ItemType.AlchemicalComponent,
		};
		var areaMobile = new AreaMobile
		{
			Id = 7,
			Mobile = new Mobile { Id = "grayWolf" },
			LootOverride = new List<LootEntry>
			{
				new() { Item = new Item { Id = "rabbitHeart" }, Percentage = 100 },
			},
		};
		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { CreateRoom() },
			Mobiles = { areaMobile },
		};

		new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { CreateWolf() },
			items: new[] { heart },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Same(heart, areaMobile.LootOverride![0].Item);
	}

	[Fact]
	public void Spawn_ResolvesAreaMobileAndInheritsStats()
	{
		var room = CreateRoom();
		room.AddAreaMobileSpawn(7);

		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
			Mobiles =
			{
				new AreaMobile { Id = 7, Mobile = new Mobile { Id = "grayWolf" }, ShortNameOverride = "the old gray wolf" },
			},
		};

		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.RespawnAreas();

		var instance = Assert.Single(game.MobileInstances);
		Assert.Equal("the old gray wolf", instance.Name);
		Assert.Equal(CreateWolf().Hitpoints, instance.MaxHitpoints);
		Assert.NotNull(room.MobileSpawns[0].Definition);
	}

	[Fact]
	public void Game_ResolvesAreaMobileClass()
	{
		var room = CreateRoom();
		room.AddAreaMobileSpawn(7);
		var warrior = new PlayerClass
		{
			Id = "warrior",
			Name = "Warrior",
			Description = "A fighter.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		};
		var areaMobile = new AreaMobile
		{
			Id = 7,
			Mobile = new Mobile { Id = "grayWolf" },
			Class = new PlayerClass { Id = "warrior" },
		};

		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
			Mobiles = { areaMobile },
		};

		new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			playerClasses: new[] { warrior },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Same(warrior, areaMobile.Class);
	}

	[Fact]
	public void Game_ThrowsForUnknownAreaMobileClass()
	{
		var room = CreateRoom();
		room.AddAreaMobileSpawn(7);
		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
			Mobiles =
			{
				new AreaMobile
				{
					Id = 7,
					Mobile = new Mobile { Id = "grayWolf" },
					Class = new PlayerClass { Id = "nope" },
				},
			},
		};

		Assert.Throws<GameDataException>(() => new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Spawn_ThrowsForUnknownAreaMobile()
	{
		var room = CreateRoom();
		room.AddAreaMobileSpawn(99);

		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
		};

		Assert.Throws<GameDataException>(() => new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void AreaMobile_RejectsUnknownAggroTypeOverride()
	{
		var areaMobile = new AreaMobile
		{
			Id = 7,
			Mobile = CreateWolf(),
			AggroTypeOverride = (AggroType)99,
		};

		Assert.Throws<GameDataException>(areaMobile.Validate);
	}

	[Fact]
	public void MobileSpawnsJson_ReadsGlobalAndAreaIds()
	{
		var json = """
		{
		  "name": "Area",
		  "description": "Desc",
		  "idRange": { "from": 1, "to": 50 },
		  "repopPeriodMinutes": 5,
		  "rooms": [
		    { "id": 1, "name": "Meadow", "description": "A meadow.", "exits": {}, "mobileSpawns": [ "grayWolf", 7 ] }
		  ],
		  "mobiles": [
		    { "id": 7, "mobile": "grayWolf", "shortName": "the old gray wolf", "flags": "sentinel", "aggroType": "none" }
		  ]
		}
		""";

		var area = GameDataSerializer.DeserializeArea(json);
		var spawns = area.Rooms[0].MobileSpawns;

		Assert.Equal("grayWolf", spawns[0].MobileId);
		Assert.Null(spawns[0].AreaMobileId);
		Assert.Equal(7, spawns[1].AreaMobileId);
		Assert.Null(spawns[1].MobileId);
		Assert.Equal("the old gray wolf", area.Mobiles[0].ShortName);
		Assert.Equal(MobileFlags.Sentinel, area.Mobiles[0].Flags);
		Assert.Equal(AggroType.None, area.Mobiles[0].AggroType);
	}
}
