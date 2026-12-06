using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class WorldTests
{
	private static Area CreateArea(int rangeFrom, int rangeTo, params Room[] rooms) => new()
	{
		Name = "Area",
		Description = "Desc",
		RoomIdRange = new RoomIdRange(rangeFrom, rangeTo),
		RepopPeriodMinutes = 5,
		Rooms = rooms.ToList(),
	};

	private static Room CreateRoom(int id, Dictionary<Direction, Room>? exits = null) => new()
	{
		Id = id,
		Name = $"Room {id}",
		Description = "Description.",
		Exits = exits ?? new Dictionary<Direction, Room>(),
	};

	[Fact]
	public void Constructor_IndexesRoomsById()
	{
		var world = new World(new[]
		{
			CreateArea(1, 10, CreateRoom(1), CreateRoom(2)),
		});

		Assert.Equal(2, world.Rooms.Count);
		Assert.Equal("Room 1", world.GetRoom(1).Name);
		Assert.True(world.TryGetRoom(2, out var room));
		Assert.Equal(2, room!.Id);
	}

	[Fact]
	public void Constructor_AllowsExitsAcrossAreas()
	{
		var world = new World(new[]
		{
			CreateArea(1, 10, CreateRoom(1, new() { [Direction.East] = new Room { Id = 11 } })),
			CreateArea(11, 20, CreateRoom(11, new() { [Direction.West] = new Room { Id = 1 } })),
		});

		Assert.Equal(11, world.GetRoom(1).Exits[Direction.East].Id);
	}

	[Fact]
	public void Constructor_ResolvesExitStubsToTheRealRooms()
	{
		var east = CreateRoom(2);
		var world = new World(new[]
		{
			CreateArea(1, 10, CreateRoom(1, new() { [Direction.East] = new Room { Id = 2 } }), east),
		});

		Assert.Same(east, world.GetRoom(1).Exits[Direction.East]);
	}

	[Fact]
	public void Constructor_ThrowsOnDuplicateRoomIdAcrossAreas()
	{
		var areas = new[]
		{
			CreateArea(1, 10, CreateRoom(1)),
			CreateArea(1, 10, CreateRoom(1)),
		};

		Assert.Throws<GameDataException>(() => new World(areas));
	}

	[Fact]
	public void Constructor_ThrowsOnExitToUnknownRoom()
	{
		var areas = new[]
		{
			CreateArea(1, 10, CreateRoom(1, new() { [Direction.North] = new Room { Id = 99 } })),
		};

		Assert.Throws<GameDataException>(() => new World(areas));
	}

	[Fact]
	public void Constructor_ThrowsOnInvalidArea()
	{
		var invalid = CreateArea(1, 10);
		invalid.Name = "";

		Assert.Throws<GameDataException>(() => new World(new[] { invalid }));
	}

	[Fact]
	public void GetRoom_ThrowsForUnknownId()
	{
		var world = new World(new[] { CreateArea(1, 10, CreateRoom(1)) });

		Assert.Throws<KeyNotFoundException>(() => world.GetRoom(5));
	}
}
