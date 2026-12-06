using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class PlayerInstanceTests
{
	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static World CreateWorld(params Room[] rooms) => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			RoomIdRange = new RoomIdRange(1, 10),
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

	[Fact]
	public void GetRoomDescription_UsesNameAndIsHere()
	{
		var inst = new PlayerInstance(CreatePlayer("Aragorn"), CreateRoom(1, "Meadow"));

		Assert.Equal("Aragorn is here.", inst.GetRoomDescription());
	}

	[Fact]
	public void AddPlayerInstance_TracksPlayerInRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");

		game.AddPlayerInstance(player, meadow);

		Assert.Same(player, Assert.Single(game.GetRoomPlayers(meadow)).Player);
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
		Assert.Same(player, Assert.Single(game.GetRoomPlayers(forest)).Player);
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

		Assert.Equal("Aragorn", Assert.Single(game.GetRoomPlayers(meadow)).Player.Name);
		Assert.Equal("Legolas", Assert.Single(game.GetRoomPlayers(forest)).Player.Name);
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
		var instance = new PlayerInstance(CreatePlayer("Aragorn"), CreateRoom(1, "Meadow"));
		instance.Player.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		instance.RestoreAll();

		Assert.True(instance.TrySpendMana(35));
		Assert.Equal(65, instance.CurrentMana);

		Assert.False(instance.TrySpendMana(100));
		Assert.Equal(65, instance.CurrentMana);
	}
}
