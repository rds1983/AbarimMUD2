using AbarimMUD.Export;
using AbarimMUD.Model;
using MUDMapBuilder;

namespace AbarimMUD.Tests;

public class AreaMapConverterTests
{
	private static Area CreateArea(string name, params Room[] rooms) => new()
	{
		Name = name,
		Description = "Desc",
		IdRange = new IdRange(1, 1000),
		RepopPeriodMinutes = 5,
		Rooms = rooms.ToList(),
	};

	private static Room MakeRoom(int id, string name, Dictionary<Direction, Room>? exits = null) => new()
	{
		Id = id,
		Name = name,
		Description = "Desc.",
		Exits = exits ?? new Dictionary<Direction, Room>(),
	};

	[Fact]
	public void ToMapArea_KeepsIntraAreaExitsAsRoomIds()
	{
		var area = CreateArea("A", MakeRoom(1, "One", new() { [Direction.East] = new Room { Id = 2 } }), MakeRoom(2, "Two"));

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 1);

		var one = map.Rooms.Single(r => r.Id == 1);
		Assert.Equal(2, one.Connections[MMBDirection.East].RoomId);
	}

	[Fact]
	public void ToMapArea_RendersCrossAreaExitAsPortal()
	{
		var area = CreateArea("A", MakeRoom(1, "One", new() { [Direction.West] = new Room { Id = 500 } }));
		var roomAreas = new Dictionary<int, string> { [1] = "A", [500] = "Eldwood" };

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 0, mobiles: null, roomAreas);

		var one = map.Rooms.Single(r => r.Id == 1);
		var portalId = one.Connections[MMBDirection.West].RoomId;
		var portal = map.Rooms.Single(r => r.Id == portalId);
		Assert.Equal(AreaMapConverter.PortalColor, portal.Color);
	}

	[Fact]
	public void ToMapArea_SharesPortalForRepeatedCrossAreaTarget()
	{
		var area = CreateArea(
			"A",
			MakeRoom(1, "One", new() { [Direction.West] = new Room { Id = 500 } }),
			MakeRoom(2, "Two", new() { [Direction.West] = new Room { Id = 500 } }));
		var roomAreas = new Dictionary<int, string> { [1] = "A", [2] = "A", [500] = "Eldwood" };

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 0, mobiles: null, roomAreas);

		var portalIds = map.Rooms
			.Where(r => r.Name == "To Eldwood #500")
			.Select(r => r.Id)
			.ToList();
		Assert.Single(portalIds);
	}

	[Fact]
	public void ToMapArea_AreaMobileWithoutShortNameOverrideUsesBaseShortName()
	{
		var baseMobile = new Mobile { Id = "cityGuard", ShortName = "a city guard" };
		var room = MakeRoom(1, "West Gate");
		room.MobileSpawns.Add(new MobileSpawnSlot { AreaMobileId = 11 });
		var area = CreateArea("Freeport", room);
		area.Mobiles.Add(new AreaMobile { Id = 11, Mobile = new Mobile { Id = "cityGuard" } });
		var mobiles = new Dictionary<string, Mobile> { ["cityGuard"] = baseMobile };

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 1, mobiles);

		var mapRoom = map.Rooms.Single(r => r.Id == 1);
		Assert.Equal("a city guard", Assert.Single(mapRoom.Contents).Text);
	}

	[Fact]
	public void ToMapArea_AreaMobileShortNameOverrideTakesPrecedence()
	{
		var baseMobile = new Mobile { Id = "cityGuard", ShortName = "a city guard" };
		var room = MakeRoom(1, "West Gate");
		room.MobileSpawns.Add(new MobileSpawnSlot { AreaMobileId = 11 });
		var area = CreateArea("Freeport", room);
		area.Mobiles.Add(new AreaMobile
		{
			Id = 11,
			Mobile = new Mobile { Id = "cityGuard" },
			ShortNameOverride = "a gate captain",
		});
		var mobiles = new Dictionary<string, Mobile> { ["cityGuard"] = baseMobile };

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 1, mobiles);

		var mapRoom = map.Rooms.Single(r => r.Id == 1);
		Assert.Equal("a gate captain", Assert.Single(mapRoom.Contents).Text);
	}

	[Fact]
	public void ToMapArea_NoPortalWhenNoRoomAreaMap()
	{
		var area = CreateArea("A", MakeRoom(1, "One", new() { [Direction.West] = new Room { Id = 500 } }));

		var map = AreaMapConverter.ToMapArea(area, spawnRoomId: 0);

		var one = map.Rooms.Single(r => r.Id == 1);
		Assert.Equal(500, one.Connections[MMBDirection.West].RoomId);
	}

	[Fact]
	public void ToMapArea_OneWayCrossExitHasNoReturnConnection()
	{
		var area = CreateArea("A", MakeRoom(1, "One", new() { [Direction.West] = new Room { Id = 500 } }));
		var roomAreas = new Dictionary<int, string> { [1] = "A", [500] = "Eldwood" };
		// The foreign room has no exits at all, so it is a one-way link.
		var allRooms = new Dictionary<int, Room>
		{
			[1] = area.Rooms[0],
			[500] = MakeRoom(500, "Trail"),
		};

		var map = AreaMapConverter.ToMapArea(area, 0, null, roomAreas, allRooms);

		var one = map.Rooms.Single(r => r.Id == 1);
		var portal = map.Rooms.Single(r => r.Id == one.Connections[MMBDirection.West].RoomId);
		Assert.Empty(portal.Connections);
	}

	[Fact]
	public void ToMapArea_TwoWayCrossExitAddsReturnConnection()
	{
		var area = CreateArea("A", MakeRoom(1, "One", new() { [Direction.West] = new Room { Id = 500 } }));
		var roomAreas = new Dictionary<int, string> { [1] = "A", [500] = "Eldwood" };
		// The foreign room points back east into area A, so it is two-way.
		var allRooms = new Dictionary<int, Room>
		{
			[1] = area.Rooms[0],
			[500] = MakeRoom(500, "Trail", new() { [Direction.East] = new Room { Id = 1 } }),
		};

		var map = AreaMapConverter.ToMapArea(area, 0, null, roomAreas, allRooms);

		var one = map.Rooms.Single(r => r.Id == 1);
		var portal = map.Rooms.Single(r => r.Id == one.Connections[MMBDirection.West].RoomId);
		Assert.True(portal.Connections.ContainsKey(MMBDirection.East));
		Assert.Equal(1, portal.Connections[MMBDirection.East].RoomId);
		Assert.Equal(MMBConnectionType.TwoWay, one.Connections[MMBDirection.West].ConnectionType);
		Assert.Equal(MMBConnectionType.TwoWay, portal.Connections[MMBDirection.East].ConnectionType);
	}
}
