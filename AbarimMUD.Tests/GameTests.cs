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
			RoomIdRange = new RoomIdRange(1, 10),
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
		StartingHitpoints = 10,
		StartingMana = 0,
		StartingMoves = 50,
		HitpointsPerLevel = 5,
		ManaPerLevel = 0,
		MovesPerLevel = 5,
	};

	[Fact]
	public void Constructor_IndexesPlayerClasses()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[] { CreateClass("warrior"), CreateClass("mage") });

		Assert.Equal(2, game.PlayerClasses.Count);
		Assert.True(game.TryGetPlayerClass("WARRIOR", out var warrior));
		Assert.Equal("warrior", warrior.Id);
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicatePlayerClass()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[] { CreateClass("warrior"), CreateClass("WARRIOR") }));
	}

	[Fact]
	public void Constructor_IndexesAccountsAndPlayers()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			new[] { CreateAccount(), CreateAccount("second") },
			new[]
			{
				new Player { Name = "Alice", AccountName = "account", Role = Role.Player },
				new Player { Name = "Bob", AccountName = "second", Role = Role.Admin },
			});

		Assert.Equal(2, game.Accounts.Count);
		Assert.Equal(2, game.Players.Count);
		Assert.Equal(Role.Admin, game.Players["bob"].Role);
	}

	[Fact]
	public void GetStartingRoom_ReturnsConfiguredRoom()
	{
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 2 },
			Array.Empty<Account>(),
			Array.Empty<Player>());

		Assert.Equal(2, game.GetStartingRoom().Id);
	}

	[Fact]
	public void GetAccount_ReturnsLinkedAccount()
	{
		var player = new Player { Name = "Alice", AccountName = "account" };
		var game = new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			new[] { CreateAccount() },
			new[] { player });

		Assert.Equal("account", game.GetAccount(player).Name);
	}

	[Fact]
	public void Constructor_ThrowsWhenStartingRoomMissing()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 99 },
			Array.Empty<Account>(),
			Array.Empty<Player>()));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateAccountsCaseInsensitive()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			new[] { CreateAccount("dup"), CreateAccount("DUP") },
			Array.Empty<Player>()));
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicatePlayersCaseInsensitive()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			new[] { CreateAccount() },
			new[]
			{
				new Player { Name = "Hero", AccountName = "account" },
				new Player { Name = "hero", AccountName = "account" },
			}));
	}

	[Fact]
	public void Constructor_ThrowsWhenPlayerLinksToUnknownAccount()
	{
		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(),
			new GameSettings { StartingRoomId = 1 },
			new[] { CreateAccount() },
			new[] { new Player { Name = "Ghost", AccountName = "nobody" } }));
	}
}
