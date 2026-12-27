using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class RoomMobileSpawnTests
{
	private static Room CreateRoom() => new()
	{
		Id = 1,
		Name = "Hall",
		Description = "A hall.",
	};

	[Fact]
	public void Validate_AcceptsEmptySpawns()
	{
		var room = CreateRoom();

		room.Validate();

		Assert.Empty(room.MobileSpawns);
	}

	[Fact]
	public void Validate_AcceptsSpawnIds()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		room.Validate();
	}

	[Fact]
	public void Validate_RejectsBlankSpawnId()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("  ");

		Assert.Throws<GameDataException>(room.Validate);
	}

	[Fact]
	public void Validate_RejectsNullSpawns()
	{
		var room = CreateRoom();
		room.MobileSpawns = null!;

		Assert.Throws<GameDataException>(room.Validate);
	}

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

	private static Mobile CreateMobile() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 3,
		Hitpoints = 25,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 2, MaximumDamage = 5 } },
	};

	[Fact]
	public void Game_AcceptsSpawnOfKnownMobile()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		var game = new Game(
			CreateWorld(room),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Single(game.Mobiles);
	}

	[Fact]
	public void Game_RejectsSpawnOfUnknownMobile()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("dragon");

		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(room),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } }));
	}

	private static Game CreateGame(Room[] rooms, params Mobile[] mobiles) => new(
		CreateWorld(rooms),
		new GameSettings { StartingRoom = new Room { Id = rooms[0].Id  }},
		Array.Empty<Account>(),
		Array.Empty<Player>(),
		mobiles,
		moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

	[Fact]
	public void Game_DoesNotSpawnMobilesOnConstruction()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { room }, CreateMobile());

		Assert.Empty(game.MobileInstances);
		Assert.Empty(game.GetRoomMobiles(room));
	}

	[Fact]
	public void Game_ResolvesSpawnStubsToTheRealMobile()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");
		var mobiles = new[] { CreateMobile() };

		CreateGame(new[] { room }, mobiles);

		Assert.Same(mobiles[0], room.MobileSpawns[0].Definition);
	}

	[Fact]
	public void Game_ThrowsOnUnknownSpawnMobile()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("dragon");

		Assert.Throws<GameDataException>(() => CreateGame(new[] { room }, CreateMobile()));
	}

	[Fact]
	public void RespawnArea_FillsEmptySlotsOnly()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");
		room.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { room }, CreateMobile());
		var area = game.World.Areas[0];

		var first = game.RespawnArea(area);
		Assert.Equal(2, first.Count);

		// Nothing was removed, so a repop adds nothing and keeps the same instances.
		var second = game.RespawnArea(area);
		Assert.Empty(second);
		Assert.Equal(2, game.MobileInstances.Count);

		// Kill one: only its slot is refilled.
		Assert.True(game.RemoveMobile(first[0]));
		var third = game.RespawnArea(area);

		Assert.Single(third);
		Assert.NotSame(first[0], third[0]);
		Assert.Equal(2, game.MobileInstances.Count);
	}

	[Fact]
	public void RespawnArea_RecordsLastRespawn()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { room }, CreateMobile());
		var area = game.World.Areas[0];
		Assert.Null(area.LastRespawn);

		game.RespawnArea(area);

		Assert.NotNull(area.LastRespawn);
	}

	[Fact]
	public void RemoveMobile_EmptiesTheSlotItOccupied()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { room }, CreateMobile());
		var area = game.World.Areas[0];
		var wolf = game.RespawnArea(area).Single();

		Assert.True(game.RemoveMobile(wolf));

		Assert.Empty(game.MobileInstances);
		Assert.Empty(game.GetRoomMobiles(room));
		Assert.True(Assert.Single(area.SpawnSlots).IsEmpty);
	}

	[Fact]
	public void RemoveMobile_ReturnsFalseForUnknownInstance()
	{
		var room = CreateRoom();
		var game = CreateGame(new[] { room }, CreateMobile());

		Assert.False(game.RemoveMobile(new MobileInstance(CreateMobile(), room)));
	}

	[Fact]
	public void RespawnArea_OnlyAffectsThatArea()
	{
		var areaOne = CreateArea(1,
			new Room { Id = 1, Name = "Meadow", Description = "A meadow.", MobileSpawns = { new MobileSpawnSlot { MobileId = "grayWolf" } } });
		var areaTwo = CreateArea(11,
			new Room { Id = 11, Name = "Forest", Description = "A forest.", MobileSpawns = { new MobileSpawnSlot { MobileId = "grayWolf" } } });

		var world = new World(new[] { areaOne, areaTwo });
		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		var other = game.RespawnArea(areaTwo).Single();
		game.RespawnArea(areaOne);

		Assert.Equal(2, game.MobileInstances.Count);
		Assert.Same(other, Assert.Single(game.GetRoomMobiles(areaTwo.Rooms[0])));
		Assert.Single(game.GetRoomMobiles(areaOne.Rooms[0]));
	}

	[Fact]
	public void RespawnAreas_SpawnsEveryArea()
	{
		var areaOne = CreateArea(1,
			new Room { Id = 1, Name = "Meadow", Description = "A meadow.", MobileSpawns = { new MobileSpawnSlot { MobileId = "grayWolf" } } });
		var areaTwo = CreateArea(11,
			new Room { Id = 11, Name = "Forest", Description = "A forest.", MobileSpawns = { new MobileSpawnSlot { MobileId = "grayWolf" } } });

		var game = new Game(
			new World(new[] { areaOne, areaTwo }),
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.RespawnAreas();

		Assert.Equal(2, game.MobileInstances.Count);
		Assert.NotNull(areaOne.LastRespawn);
		Assert.NotNull(areaTwo.LastRespawn);
	}

	private static Area CreateArea(int from, params Room[] rooms) => new()
	{
		Name = $"Area {from}",
		Description = "Desc",
		IdRange = new IdRange(from, from + 49),
		RepopPeriodMinutes = 5,
		Rooms = rooms.ToList(),
	};

	[Fact]
	public void TryMoveMobile_MovesInstanceBetweenRooms()
	{
		var meadow = CreateRoom();
		var forest = new Room { Id = 2, Name = "Forest", Description = "A forest." };
		meadow.Exits[Direction.East] = new Room { Id = 2 };
		forest.Exits[Direction.West] = new Room { Id = 1 };
		meadow.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { meadow, forest }, CreateMobile());
		game.RespawnAreas();
		var wolf = game.GetRoomMobiles(meadow).Single();

		Assert.True(game.TryMoveMobile(wolf, Direction.East));

		Assert.Empty(game.GetRoomMobiles(meadow));
		Assert.Same(wolf, Assert.Single(game.GetRoomMobiles(forest)));
		Assert.Same(forest, wolf.CurrentRoom);

		Assert.True(game.TryMoveMobile(wolf, Direction.West));
		Assert.Same(meadow, wolf.CurrentRoom);
	}

	[Fact]
	public void TryMoveMobile_LeavesMobileWhenNoExit()
	{
		var meadow = CreateRoom();
		meadow.AddMobileSpawn("grayWolf");

		var game = CreateGame(new[] { meadow }, CreateMobile());
		game.RespawnAreas();
		var wolf = game.GetRoomMobiles(meadow).Single();

		Assert.False(game.TryMoveMobile(wolf, Direction.North));
		Assert.Same(meadow, wolf.CurrentRoom);
		Assert.Same(wolf, Assert.Single(game.GetRoomMobiles(meadow)));
	}

	[Fact]
	public void TryMoveMobile_RejectsUnknownInstance()
	{
		var meadow = CreateRoom();
		var game = CreateGame(new[] { meadow }, CreateMobile());

		var stranger = new MobileInstance(CreateMobile(), meadow);

		Assert.False(game.TryMoveMobile(stranger, Direction.North));
	}

	[Fact]
	public void Area_BuildSpawnSlots_CreatesOneSlotPerDeclaredSpawn()
	{
		var meadow = CreateRoom();
		var forest = new Room { Id = 2, Name = "Forest", Description = "A forest." };
		meadow.AddMobileSpawn("grayWolf");
		meadow.AddMobileSpawn("grayWolf");
		forest.AddMobileSpawn("grayWolf");

		var area = CreateArea(1, meadow, forest);
		new World(new[] { area });

		Assert.Equal(3, area.SpawnSlots.Count);
		Assert.Equal(2, area.SpawnSlots.Count(s => s.Room == meadow));
		Assert.Single(area.SpawnSlots, s => s.Room == forest);
		Assert.All(area.SpawnSlots, s => Assert.True(s.IsEmpty));
	}
}
