using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Services;

namespace AbarimMUD.Tests;

public sealed class ServicesTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-svc-tests-" + Guid.NewGuid().ToString("N"));

	private readonly Game _game;
	private readonly GameStore _store;
	private readonly Item _sword = new()
	{
		Id = "ironSword",
		ShortName = "an iron sword",
		Description = "An iron sword.",
		Keywords = { "sword" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Slash,
		DamageRange = new ValueRange(3, 7),
	};
	private readonly PlayerClass _warrior = new()
	{
		Id = "warrior",
		Name = "Warrior",
		Description = "A fighter.",
		StartingHitpoints = 200,
		StartingMana = 100,
		StartingMoves = 150,
		HitpointsPerLevel = 12,
		ManaPerLevel = 0,
		MovesPerLevel = 8,
		StartingSkillPoints = 1,
		StartingGold = 1000,
		StartingEquipment = new List<Item>(),
	};

	public ServicesTests()
	{
		Directory.CreateDirectory(_dataDirectory);

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				IdRange = new IdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Start", Description = "Desc." } },
			},
		});

		_game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[] { _warrior },
			items: new[] { _sword },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		_store = new GameStore(_dataDirectory);
		GameContext.Game = _game;
		GameContext.Store = _store;
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	[Fact]
	public void Register_CreatesAndPersistsAccount()
	{
		var account = AccountService.Register("hero", "secret");

		Assert.Equal("hero", account.Name);
		Assert.True(_game.TryGetAccount("hero", out _));
		Assert.NotEqual(default, account.CreationDateTime);
		Assert.Null(account.LastLoginDateTime);

		var path = AccountPaths.GetAccountFilePath(_dataDirectory, "hero");
		Assert.True(File.Exists(path));
	}

	[Fact]
	public void Login_StampsAccountLastLogin()
	{
		var account = AccountService.Register("hero", "secret");
		Assert.Null(account.LastLoginDateTime);

		var loggedIn = AccountService.Login("hero", "secret");

		Assert.NotEqual(default, loggedIn.LastLoginDateTime);
	}

	[Fact]
	public void CreatePlayer_StampsCreationDateTime()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		Assert.NotEqual(default, player.CreationDateTime);
		Assert.Null(player.LastLoginDateTime);
	}

	[Fact]
	public async Task Register_ConcurrentSameNameOnlyOneSucceeds()
	{
		var successes = 0;
		var attempts = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
		{
			try
			{
				AccountService.Register("hero", "secret");
				Interlocked.Increment(ref successes);
			}
			catch (GameActionException)
			{
			}
		}));

		await Task.WhenAll(attempts);

		Assert.Equal(1, successes);
	}

	[Fact]
	public async Task CreatePlayer_ConcurrentSameNameOnlyOneOwner()
	{
		var account = AccountService.Register("hero", "secret");
		var successes = 0;
		var attempts = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
		{
			try
			{
				PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);
				Interlocked.Increment(ref successes);
			}
			catch (GameActionException)
			{
			}
		}));

		await Task.WhenAll(attempts);

		Assert.Equal(1, successes);
		Assert.Single(_game.Players);
		Assert.Equal(Role.Owner, _game.Players["aragorn"].Role);
	}

	[Fact]
	public void Register_RejectsDuplicateAccount()
	{
		AccountService.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => AccountService.Register("HERO", "other"));
	}

	[Theory]
	[InlineData("hero")]
	[InlineData("HERO")]
	[InlineData("Hero")]
	[InlineData("  hero  ")]
	public void Register_RejectsDuplicateAccountCaseInsensitiveAndTrimmed(string duplicate)
	{
		AccountService.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => AccountService.Register(duplicate, "other"));
	}

	[Fact]
	public void Register_StoresTrimmedName()
	{
		var account = AccountService.Register("  hero  ", "secret");

		Assert.Equal("hero", account.Name);
	}

	[Fact]
	public void CreatePlayer_RejectsDuplicatePlayerCaseInsensitiveAndTrimmed()
	{
		var account = AccountService.Register("hero", "secret");
		PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		foreach (var duplicate in new[] { "aragorn", "ARAGORN", "  Aragorn  " })
			Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, duplicate, _warrior, Sex.Male));
	}

	[Fact]
	public void Register_RejectsInvalidName()
	{
		Assert.Throws<GameActionException>(() => AccountService.Register("x", "secret"));
	}

	[Fact]
	public void Register_RejectsShortPassword()
	{
		Assert.Throws<GameActionException>(() => AccountService.Register("hero", "ab"));
	}

	[Fact]
	public void Login_ReturnsAccountForCorrectCredentials()
	{
		AccountService.Register("hero", "secret");

		var account = AccountService.Login("hero", "secret");

		Assert.Equal("hero", account.Name);
	}

	[Fact]
	public void Login_RejectsWrongPassword()
	{
		AccountService.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => AccountService.Login("hero", "nope"));
	}

	[Fact]
	public void Login_RejectsUnknownAccount()
	{
		Assert.Throws<GameActionException>(() => AccountService.Login("ghost", "secret"));
	}

	[Fact]
	public void CreatePlayer_IsEquippedWithStartingGearAndPersistsIt()
	{
		_warrior.StartingEquipment.Add(_sword);
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		Assert.Same(_sword, player.Equipment.Weapon!.Definition);

		// The saved player file lists the worn item id.
		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "hero", "Aragorn");
		Assert.Contains("ironSword", File.ReadAllText(path));
	}

	[Fact]
	public void CreatePlayer_PersistsPlayerAndLogsDirectory()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "hero", "Aragorn");
		Assert.True(File.Exists(path));
		Assert.True(Directory.Exists(
			AccountPaths.GetPlayerLogsDirectory(_dataDirectory, "hero", "Aragorn")));
		Assert.Equal(account.Name, player.Account.Name);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerIsOwner_RestArePlayer()
	{
		var account = AccountService.Register("hero", "secret");

		var first = PlayerService.CreatePlayer(account, "First", _warrior, Sex.Male);
		var second = PlayerService.CreatePlayer(account, "Second", _warrior, Sex.Male);

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerAcrossAccountsIsOwner()
	{
		var accountA = AccountService.Register("alpha", "secret");
		var accountB = AccountService.Register("beta", "secret");

		var first = PlayerService.CreatePlayer(accountA, "First", _warrior, Sex.Male);
		var second = PlayerService.CreatePlayer(accountB, "Second", _warrior, Sex.Male);

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_RejectsDuplicateName()
	{
		var account = AccountService.Register("hero", "secret");
		PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, "aragorn", _warrior, Sex.Male));
	}

	[Fact]
	public void CreatePlayer_RejectsInvalidName()
	{
		var account = AccountService.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, "x", _warrior, Sex.Male));
	}

	[Fact]
	public void CreatePlayer_StoresClassAndSex()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Female);

		Assert.Same(_warrior, player.Class);
		Assert.Equal(Sex.Female, player.Sex);
	}

	[Fact]
	public void CreatePlayer_GrantsStartingSkillPoints()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		Assert.Equal(1, player.SkillPoints);
	}

	[Fact]
	public void CreatePlayer_GrantsStartingGold()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn", _warrior, Sex.Male);

		Assert.Equal(1000L, player.Gold);
	}

	[Fact]
	public void CreatePlayer_RejectsUnknownClass()
	{
		var account = AccountService.Register("hero", "secret");
		var unknown = new PlayerClass { Id = "nope" };

		Assert.Throws<GameActionException>(() =>
			PlayerService.CreatePlayer(account, "Aragorn", unknown, Sex.Male));
	}

	[Fact]
	public void GetPlayers_ReturnsOnlyAccountsPlayersSorted()
	{
		var account = AccountService.Register("hero", "secret");
		var other = AccountService.Register("other", "secret");
		PlayerService.CreatePlayer(account, "Zed", _warrior, Sex.Male);
		PlayerService.CreatePlayer(account, "Alice", _warrior, Sex.Male);
		PlayerService.CreatePlayer(other, "Bob", _warrior, Sex.Male);

		var players = PlayerService.GetPlayers(account);

		Assert.Equal(new[] { "Alice", "Zed" }, players.Select(p => p.Name));
	}
}
