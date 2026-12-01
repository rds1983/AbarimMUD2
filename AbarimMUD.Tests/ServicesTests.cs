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
	private readonly AccountService _accounts;
	private readonly PlayerService _players;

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
		_accounts = new AccountService(_game, _store);
		_players = new PlayerService(_game, _store);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	[Fact]
	public void Register_CreatesAndPersistsAccount()
	{
		var account = _accounts.Register("hero", "secret");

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
				_accounts.Register("hero", "secret");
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
		var account = _accounts.Register("hero", "secret");
		var successes = 0;
		var attempts = Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
		{
			try
			{
				_players.CreatePlayer(account, "Aragorn");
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
		_accounts.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => _accounts.Register("HERO", "other"));
	}

	[Theory]
	[InlineData("hero")]
	[InlineData("HERO")]
	[InlineData("Hero")]
	[InlineData("  hero  ")]
	public void Register_RejectsDuplicateAccountCaseInsensitiveAndTrimmed(string duplicate)
	{
		_accounts.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => _accounts.Register(duplicate, "other"));
	}

	[Fact]
	public void Register_StoresTrimmedName()
	{
		var account = _accounts.Register("  hero  ", "secret");

		Assert.Equal("hero", account.Name);
	}

	[Fact]
	public void CreatePlayer_RejectsDuplicatePlayerCaseInsensitiveAndTrimmed()
	{
		var account = _accounts.Register("hero", "secret");
		_players.CreatePlayer(account, "Aragorn");

		foreach (var duplicate in new[] { "aragorn", "ARAGORN", "  Aragorn  " })
			Assert.Throws<GameActionException>(() => _players.CreatePlayer(account, duplicate));
	}

	[Fact]
	public void Register_RejectsInvalidName()
	{
		Assert.Throws<GameActionException>(() => _accounts.Register("x", "secret"));
	}

	[Fact]
	public void Register_RejectsShortPassword()
	{
		Assert.Throws<GameActionException>(() => _accounts.Register("hero", "ab"));
	}

	[Fact]
	public void Login_ReturnsAccountForCorrectCredentials()
	{
		_accounts.Register("hero", "secret");

		var account = _accounts.Login("hero", "secret");

		Assert.Equal("hero", account.Name);
	}

	[Fact]
	public void Login_RejectsWrongPassword()
	{
		_accounts.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => _accounts.Login("hero", "nope"));
	}

	[Fact]
	public void Login_RejectsUnknownAccount()
	{
		Assert.Throws<GameActionException>(() => _accounts.Login("ghost", "secret"));
	}

	[Fact]
	public void CreatePlayer_PersistsPlayerAndLogsDirectory()
	{
		var account = _accounts.Register("hero", "secret");

		var player = _players.CreatePlayer(account, "Aragorn");

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "hero", "Aragorn");
		Assert.True(File.Exists(path));
		Assert.True(Directory.Exists(
			AccountPaths.GetPlayerLogsDirectory(_dataDirectory, "hero", "Aragorn")));
		Assert.Equal(account.Name, player.AccountName);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerIsOwner_RestArePlayer()
	{
		var account = _accounts.Register("hero", "secret");

		var first = _players.CreatePlayer(account, "First");
		var second = _players.CreatePlayer(account, "Second");

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_FirstPlayerAcrossAccountsIsOwner()
	{
		var accountA = _accounts.Register("alpha", "secret");
		var accountB = _accounts.Register("beta", "secret");

		var first = _players.CreatePlayer(accountA, "First");
		var second = _players.CreatePlayer(accountB, "Second");

		Assert.Equal(Role.Owner, first.Role);
		Assert.Equal(Role.Player, second.Role);
	}

	[Fact]
	public void CreatePlayer_RejectsDuplicateName()
	{
		var account = _accounts.Register("hero", "secret");
		_players.CreatePlayer(account, "Aragorn");

		Assert.Throws<GameActionException>(() => _players.CreatePlayer(account, "aragorn"));
	}

	[Fact]
	public void CreatePlayer_RejectsInvalidName()
	{
		var account = _accounts.Register("hero", "secret");

		Assert.Throws<GameActionException>(() => _players.CreatePlayer(account, "x"));
	}

	[Fact]
	public void GetPlayers_ReturnsOnlyAccountsPlayersSorted()
	{
		var account = _accounts.Register("hero", "secret");
		var other = _accounts.Register("other", "secret");
		_players.CreatePlayer(account, "Zed");
		_players.CreatePlayer(account, "Alice");
		_players.CreatePlayer(other, "Bob");

		var players = _players.GetPlayers(account);

		Assert.Equal(new[] { "Alice", "Zed" }, players.Select(p => p.Name));
	}
}
