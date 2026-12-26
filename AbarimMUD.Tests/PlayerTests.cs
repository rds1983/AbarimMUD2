using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class PlayerTests
{
	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static World CreateWorld(params Room[] rooms) => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms = rooms.ToList(),
		},
	});

	private static Game CreateGame(params Room[] rooms) => new(
		CreateWorld(rooms),
		new GameSettings { StartingRoom = new Room { Id = rooms[0].Id  }},
		Array.Empty<Account>(),
		Array.Empty<Player>());

	private static Player CreatePlayer(string name) =>
		new() { Name = name, Account = new Account { Name = "account" } };

	public PlayerTests()
	{
		// A player's stats (the unarmed attack range) read the game settings.
		GameContext.Game = CreateGame(CreateRoom(1, "Meadow"));
	}

	[Fact]
	public void Player_IsACreature()
	{
		Assert.IsAssignableFrom<Creature>(CreatePlayer("Aragorn"));
	}

	[Fact]
	public void Player_StartsOffline()
	{
		var player = CreatePlayer("Aragorn");

		Assert.Null(player.CurrentRoom);
		Assert.False(player.IsInWorld);
	}

	[Fact]
	public void AddPlayerInstance_TracksPlayerInRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");

		game.AddPlayerInstance(player, meadow);

		Assert.Same(player, Assert.Single(game.GetRoomPlayers(meadow)));
		Assert.Single(game.PlayerInstances);
	}

	[Fact]
	public void AddPlayerInstance_IsIdempotentAndMoves()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		var game = CreateGame(meadow, forest);
		var player = CreatePlayer("Aragorn");

		game.AddPlayerInstance(player, meadow);
		game.AddPlayerInstance(player, forest);

		Assert.Single(game.PlayerInstances);
		Assert.Empty(game.GetRoomPlayers(meadow));
		Assert.Same(player, Assert.Single(game.GetRoomPlayers(forest)));
	}

	[Fact]
	public void RemovePlayerInstance_TakesPlayerOutOfTheWorld()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");
		game.AddPlayerInstance(player, meadow);

		Assert.True(game.RemovePlayerInstance(player));

		Assert.Empty(game.PlayerInstances);
		Assert.Empty(game.GetRoomPlayers(meadow));
		Assert.Null(player.CurrentRoom);
	}

	[Fact]
	public void RemovePlayerInstance_ReturnsFalseWhenNotPresent()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);

		Assert.False(game.RemovePlayerInstance(CreatePlayer("Ghost")));
	}

	[Fact]
	public void GetRoomPlayers_OnlyReturnsPlayersInThatRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		var game = CreateGame(meadow, forest);

		game.AddPlayerInstance(CreatePlayer("Aragorn"), meadow);
		game.AddPlayerInstance(CreatePlayer("Legolas"), forest);

		Assert.Equal("Aragorn", Assert.Single(game.GetRoomPlayers(meadow)).Name);
		Assert.Equal("Legolas", Assert.Single(game.GetRoomPlayers(forest)).Name);
	}

	[Fact]
	public void AddPlayerInstance_FillsCurrentStatsToMax()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");
		player.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };

		var instance = game.AddPlayerInstance(player, meadow);

		Assert.Equal(instance.MaxHitpoints, instance.CurrentHitpoints);
		Assert.Equal(instance.MaxMana, instance.CurrentMana);
		Assert.Equal(instance.MaxMoves, instance.CurrentMoves);
	}

	[Fact]
	public void TrySpendMana_SpendsWhenEnoughElseNothing()
	{
		var player = CreatePlayer("Aragorn");
		player.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		player.RestoreAll();

		Assert.True(player.TrySpendMana(35));
		Assert.Equal(65, player.CurrentMana);

		Assert.False(player.TrySpendMana(100));
		Assert.Equal(65, player.CurrentMana);
	}

	[Fact]
	public void Player_RejectsNegativeExperience()
	{
		var player = CreatePlayer("Aragorn");
		player.Experience = -1;

		Assert.Throws<GameDataException>(player.Validate);
	}
}
