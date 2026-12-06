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

	public ServicesTests()
	{
		Directory.CreateDirectory(_dataDirectory);

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Start", Description = "Desc." } },
			},
		});

		_game = new Game(world, new GameSettings { StartingRoomId = 1 }, Array.Empty<Account>(), Array.Empty<Player>());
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

		var path = AccountPaths.GetAccountFilePath(_dataDirectory, "hero");
		Assert.True(File.Exists(path));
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
				PlayerService.CreatePlayer(account, "Aragorn");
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
		PlayerService.CreatePlayer(account, "Aragorn");

		foreach (var duplicate in new[] { "aragorn", "ARAGORN", "  Aragorn  " })
			Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, duplicate));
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
	public void CreatePlayer_PersistsPlayerAndLogsDirectory()
	{
		var account = AccountService.Register("hero", "secret");

		var player = PlayerService.CreatePlayer(account, "Aragorn");

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "hero", "Aragorn");
		Assert.True(File.Exists(path));
		Assert.True(Directory.Exists(
			AccountPaths.GetPlayerLogsDirectory(_dataDirectory, "hero", "Aragorn")));
		Assert.Equal(account.Name, player.AccountName);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerIsOwner_RestArePlayer()
	{
		var account = AccountService.Register("hero", "secret");

		var first = PlayerService.CreatePlayer(account, "First");
		var second = PlayerService.CreatePlayer(account, "Second");

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerAcrossAccountsIsOwner()
	{
		var accountA = AccountService.Register("alpha", "secret");
		var accountB = AccountService.Register("beta", "secret");

		var first = PlayerService.CreatePlayer(accountA, "First");
		var second = PlayerService.CreatePlayer(accountB, "Second");

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_RejectsDuplicateName()
	{
		var account = AccountService.Register("hero", "secret");
		PlayerService.CreatePlayer(account, "Aragorn");

		Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, "aragorn"));
	}

	[Fact]
	public void CreatePlayer_RejectsInvalidName()
	{
		var account = AccountService.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => PlayerService.CreatePlayer(account, "x"));
	}

	[Fact]
	public void GetPlayers_ReturnsOnlyAccountsPlayersSorted()
	{
		var account = AccountService.Register("hero", "secret");
		var other = AccountService.Register("other", "secret");
		PlayerService.CreatePlayer(account, "Zed");
		PlayerService.CreatePlayer(account, "Alice");
		PlayerService.CreatePlayer(other, "Bob");

		var players = PlayerService.GetPlayers(account);

		Assert.Equal(new[] { "Alice", "Zed" }, players.Select(p => p.Name));
	}
}
