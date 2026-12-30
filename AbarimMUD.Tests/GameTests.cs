using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class GameTests
{
	private static World CreateWorld() => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms =
			{
				new Room { Id = 1, Name = "Start", Description = "Desc." },
				new Room { Id = 2, Name = "Next", Description = "Desc." },
			},
		},
	});

	private static Account CreateAccount(string name = "account")
	{
		var account = new Account { Name = name };
		account.SetPassword("secret");
		return account;
	}

	private static PlayerClass CreateClass(string id) => new()
	{
		Id = id,
		Name = id,
		Description = "Desc.",
		StartingHitpoints = 100,
		StartingMana = 100,
		StartingMoves = 100,
		HitpointsPerLevel = 5,
		ManaPerLevel = 0,
		MovesPerLevel = 5,
	};

	[Fact]
	public void Constructor_IndexesPlayerClasses()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[] { CreateClass("warrior"), CreateClass("mage") },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal(2, game.PlayerClasses.Count);
		Assert.True(game.TryGetPlayerClass("WARRIOR", out var warrior));
		Assert.Equal("warrior", warrior.Id);
	}

	[Fact]
	public void Constructor_ResolvesMobileAbilities()
	{
		var ability = new Ability
		{
			Id = "cureLightWounds",
			Name = "Cure Light Wounds",
			Description = "Heals wounds.",
			Type = AbilityType.Spell,
		};
		var mobile = new Mobile
		{
			Id = "healer",
			ShortName = "the healer",
			Description = "A healer.",
			Keywords = { "healer" },
			Mana = 1000,
			Hitpoints = 100,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
			Abilities = { [new Ability { Id = "cureLightWounds" }] = 5 },
		};

		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { mobile },
			abilities: new[] { ability },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal(5, game.Mobiles["healer"].Abilities[ability]);
	}

	[Fact]
	public void Constructor_ThrowsWhenMobileReferencesUnknownAbility()
	{
		var mobile = new Mobile
		{
			Id = "healer",
			ShortName = "the healer",
			Description = "A healer.",
			Keywords = { "healer" },
			Hitpoints = 100,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
			Abilities = { [new Ability { Id = "missing" }] = 1 },
		};

		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { mobile },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicatePlayerClass()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[] { CreateClass("warrior"), CreateClass("WARRIOR") },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsWhenMoveCostsAreNotConfigured()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>()));
	}

	[Fact]
	public void Constructor_ThrowsWhenRoomTypeHasNoMoveCost()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Street, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateMoveCost()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[]
			{
				new MoveCost { Type = RoomType.Indoor, Moves = 1 },
				new MoveCost { Type = RoomType.Indoor, Moves = 2 },
			}));
	}

	[Fact]
	public void GetMoveCost_ReturnsConfiguredRoomTypeCost()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 5 } });

		Assert.Equal(5, game.GetMoveCost(game.World.GetRoom(1)));
		Assert.Equal(5, game.MoveCosts[RoomType.Indoor].Moves);
	}

	[Fact]
	public void Constructor_IndexesLevelCosts()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			levelCosts: new[] { new LevelCost { Level = 2, Experience = 2000 } },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Single(game.LevelCosts);
		Assert.True(game.TryGetLevelCost(2, out var levelCost));
		Assert.Equal(2000L, levelCost.Experience);
		Assert.False(game.TryGetLevelCost(3, out _));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateLevelCost()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			levelCosts: new[]
			{
				new LevelCost { Level = 2, Experience = 2000 },
				new LevelCost { Level = 2, Experience = 3000 },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void GetSkillCost_ClampsAboveHighestConfiguredPoints()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			skillCosts: new[]
			{
				new SkillCost { PointsSpent = 0, Gold = 10 },
				new SkillCost { PointsSpent = 100, Gold = 1000 },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal(10L, game.GetSkillCost(0).Gold);
		Assert.Equal(1000L, game.GetSkillCost(100).Gold);
		Assert.Equal(1000L, game.GetSkillCost(250).Gold);
		Assert.Throws<ArgumentOutOfRangeException>(() => game.GetSkillCost(-1));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateSkillCost()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			skillCosts: new[]
			{
				new SkillCost { PointsSpent = 0, Gold = 10 },
				new SkillCost { PointsSpent = 0, Gold = 20 },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_IndexesAccountsAndPlayers()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { CreateAccount(), CreateAccount("second") },
			new[]
			{
				new Player { Name = "Alice", Account = new Account { Name = "account" }, Role = Role.Player },
				new Player { Name = "Bob", Account = new Account { Name = "second" }, Role = Role.Admin },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal(2, game.Accounts.Count);
		Assert.Equal(2, game.Players.Count);
		Assert.Equal(Role.Admin, game.Players["bob"].Role);
	}

	[Fact]
	public void GetStartingRoom_ReturnsConfiguredRoom()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 2  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal(2, game.GetStartingRoom().Id);
	}

	[Fact]
	public void SpawnMobile_AddsAndRemovesTrackedInstance()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		var room = game.World.GetRoom(1);
		var mobile = new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
		};

		var instance = game.SpawnMobile(mobile, room);

		Assert.Same(instance, Assert.Single(game.MobileInstances));
		Assert.Same(room, instance.CurrentRoom);
		Assert.Contains(instance, game.GetRoomCreatures(room));

		Assert.True(game.RemoveMobile(instance));
		Assert.Empty(game.MobileInstances);
	}

	[Fact]
	public void GetAccount_ReturnsLinkedAccount()
	{
		var player = new Player { Name = "Alice", Account = new Account { Name = "account" } };
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { CreateAccount() },
			new[] { player },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Equal("account", game.GetAccount(player).Name);
	}

	[Fact]
	public void Constructor_ThrowsWhenStartingRoomMissing()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 99  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateAccountsCaseInsensitive()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { CreateAccount("dup"), CreateAccount("DUP") },
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicatePlayersCaseInsensitive()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { CreateAccount() },
			new[]
			{
				new Player { Name = "Hero", Account = new Account { Name = "account" } },
				new Player { Name = "hero", Account = new Account { Name = "account" } },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	[Fact]
	public void Constructor_ThrowsWhenPlayerLinksToUnknownAccount()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { CreateAccount() },
			new[] { new Player { Name = "Ghost", Account = new Account { Name = "nobody" } } },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}
}
