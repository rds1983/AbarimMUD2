using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class GameDataSerializerTests
{
	private const string ValidAreaJson = """
        {
          "name": "Test Area",
          "description": "An area used by tests.",
          "roomIdRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            {
              "id": 1,
              "name": "Hall",
              "description": "A plain stone hall.",
              "exits": { "east": 2, "up": 3 }
            },
            {
              "id": 2,
              "name": "Chamber",
              "description": "A small dusty chamber.",
              "exits": { "west": 1 }
            },
            {
              "id": 3,
              "name": "Loft",
              "description": "A loft above the hall.",
              "exits": { "down": 1 }
            }
          ]
        }
        """;

	[Fact]
	public void DeserializeArea_ReadsAllProperties()
	{
		var area = GameDataSerializer.DeserializeArea(ValidAreaJson);

		Assert.Equal("Test Area", area.Name);
		Assert.Equal("An area used by tests.", area.Description);
		Assert.Equal(new RoomIdRange(1, 10), area.RoomIdRange);
		Assert.Equal(5, area.RepopPeriodMinutes);
		Assert.Equal(3, area.Rooms.Count);
	}

	[Fact]
	public void DeserializeArea_ReadsExitsByDirection()
	{
		var area = GameDataSerializer.DeserializeArea(ValidAreaJson);
		var hall = area.Rooms.Single(r => r.Id == 1);

		Assert.Equal(2, hall.Exits[Direction.East].Id);
		Assert.Equal(3, hall.Exits[Direction.Up].Id);
		Assert.False(hall.Exits.ContainsKey(Direction.West));
	}

	[Fact]
	public void DeserializeArea_IsCaseInsensitiveForDirections()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "roomIdRange": { "from": 1, "to": 5 },
              "repopPeriodMinutes": 1,
              "rooms": [
                { "id": 1, "name": "A", "description": "D", "exits": { "NORTH": 2 } },
                { "id": 2, "name": "B", "description": "D", "exits": { "South": 1 } }
              ]
            }
            """;

		var area = GameDataSerializer.DeserializeArea(json);

		Assert.Equal(2, area.Rooms[0].Exits[Direction.North].Id);
		Assert.Equal(1, area.Rooms[1].Exits[Direction.South].Id);
	}

	[Fact]
	public void DeserializeArea_ThrowsOnUnknownDirection()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "roomIdRange": { "from": 1, "to": 5 },
              "repopPeriodMinutes": 1,
              "rooms": [
                { "id": 1, "name": "A", "description": "D", "exits": { "left": 2 } }
              ]
            }
            """;

		Assert.Throws<GameDataException>(() => GameDataSerializer.DeserializeArea(json));
	}

	[Fact]
	public void DeserializeArea_ThrowsOnDuplicateDirection()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "roomIdRange": { "from": 1, "to": 5 },
              "repopPeriodMinutes": 1,
              "rooms": [
                { "id": 1, "name": "A", "description": "D", "exits": { "east": 2, "East": 3 } }
              ]
            }
            """;

		Assert.Throws<GameDataException>(() => GameDataSerializer.DeserializeArea(json));
	}

	[Fact]
	public void SerializeArea_RoundTripsExits()
	{
		var original = GameDataSerializer.DeserializeArea(ValidAreaJson);

		var roundTripped = GameDataSerializer.DeserializeArea(
			GameDataSerializer.SerializeArea(original));

		var expected = original.Rooms.Single(r => r.Id == 1).Exits;
		var actual = roundTripped.Rooms.Single(r => r.Id == 1).Exits;

		Assert.Equal(expected.Count, actual.Count);
		foreach (var (direction, room) in expected)
			Assert.Equal(room.Id, actual[direction].Id);
	}

	[Fact]
	public void PlayerDescription_RoundTrips()
	{
		var original = new Player
		{
			Name = "Aragorn",
			Role = Role.Player,
			Description = "A tall ranger with a weather-beaten cloak.",
		};

		var roundTripped = GameDataSerializer.DeserializePlayer(
			GameDataSerializer.SerializePlayer(original));

		Assert.Equal("A tall ranger with a weather-beaten cloak.", roundTripped.Description);
	}

	[Fact]
	public void PlayerDescription_IsOptional()
	{
		var original = new Player { Name = "Aragorn", Role = Role.Player };

		var roundTripped = GameDataSerializer.DeserializePlayer(
			GameDataSerializer.SerializePlayer(original));

		Assert.Null(roundTripped.Description);
	}

	[Fact]
	public void Player_RoundTripsSexAndClass()
	{
		var original = new Player
		{
			Name = "Aragorn",
			Role = Role.Player,
			Sex = Sex.Female,
			Class = new PlayerClass { Id = "ranger" },
		};

		var roundTripped = GameDataSerializer.DeserializePlayer(
			GameDataSerializer.SerializePlayer(original));

		Assert.Equal(Sex.Female, roundTripped.Sex);
		Assert.Equal("ranger", roundTripped.Class.Id);
	}
}
