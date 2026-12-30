using System.Text.Json;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class GameDataSerializerTests
{
	private const string ValidAreaJson = """
        {
          "name": "Test Area",
          "description": "An area used by tests.",
          "idRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            {
              "id": 1,
              "name": "Hall",
              "description": "A plain stone hall.",
              "type": "indoor",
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
		Assert.Equal(new IdRange(1, 10), area.IdRange);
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
	public void DeserializeArea_ReadsAndRoundTripsRoomType()
	{
		var area = GameDataSerializer.DeserializeArea(ValidAreaJson);

		Assert.Equal(RoomType.Indoor, area.Rooms.Single(r => r.Id == 1).Type);
		Assert.Equal(RoomType.Indoor, area.Rooms.Single(r => r.Id == 2).Type);

		var roundTripped = GameDataSerializer.DeserializeArea(
			GameDataSerializer.SerializeArea(area));
		Assert.Equal(RoomType.Indoor, roundTripped.Rooms.Single(r => r.Id == 1).Type);
	}

	[Fact]
	public void MoveCosts_RoundTrip()
	{
		var costs = new List<MoveCost>
		{
			new() { Type = RoomType.Street, Moves = 1 },
			new() { Type = RoomType.Woodland, Moves = 3 },
		};

		var roundTripped = GameDataSerializer.DeserializeMoveCosts(
			GameDataSerializer.SerializeMoveCosts(costs));

		Assert.Equal(2, roundTripped.Count);
		Assert.Equal(RoomType.Street, roundTripped[0].Type);
		Assert.Equal(1, roundTripped[0].Moves);
		Assert.Equal(RoomType.Woodland, roundTripped[1].Type);
		Assert.Equal(3, roundTripped[1].Moves);
	}

	[Fact]
	public void DeserializeArea_IsCaseInsensitiveForDirections()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "idRange": { "from": 1, "to": 5 },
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
	public void DeserializeArea_ThrowsOnUnknownRoomType()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "idRange": { "from": 1, "to": 5 },
              "repopPeriodMinutes": 1,
              "rooms": [
                { "id": 1, "name": "A", "description": "D", "type": "lava", "exits": {} }
              ]
            }
            """;

		Assert.Throws<GameDataException>(() => GameDataSerializer.DeserializeArea(json));
	}

	[Fact]
	public void DeserializeArea_ThrowsOnUnknownDirection()
	{
		const string json = """
            {
              "name": "Area",
              "description": "Desc",
              "idRange": { "from": 1, "to": 5 },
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
              "idRange": { "from": 1, "to": 5 },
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
			StabWeapon = "dagger",
			IgnoreAggro = true,
		};

		var roundTripped = GameDataSerializer.DeserializePlayer(
			GameDataSerializer.SerializePlayer(original));

		Assert.Equal(Sex.Female, roundTripped.Sex);
		Assert.Equal("ranger", roundTripped.Class.Id);
		Assert.Equal("dagger", roundTripped.StabWeapon);
		Assert.True(roundTripped.IgnoreAggro);
	}

	[Fact]
	public void Long_SerializesWithThousandsSeparators()
	{
		var json = JsonSerializer.Serialize(1_234_567L, GameDataSerializer.Options);

		Assert.Equal("\"1,234,567\"", json);
	}

	[Fact]
	public void Long_ReadsFormattedStringAndPlainNumber()
	{
		Assert.Equal(
			1_234_567L,
			JsonSerializer.Deserialize<long>("\"1,234,567\"", GameDataSerializer.Options));
		Assert.Equal(
			1_234_567L,
			JsonSerializer.Deserialize<long>("1234567", GameDataSerializer.Options));
	}

	[Theory]
	[InlineData("\"1,23\"")]
	[InlineData("\"12,34,567\"")]
	[InlineData("\"abc\"")]
	public void Long_RejectsMalformedValues(string json)
	{
		Assert.Throws<JsonException>(
			() => JsonSerializer.Deserialize<long>(json, GameDataSerializer.Options));
	}

	[Fact]
	public void MobileExperience_SerializesWithThousandsSeparatorsAndRoundTrips()
	{
		var original = new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Experience = 1_234_567,
			AggroType = AggroType.Protective,
		};

		var json = GameDataSerializer.SerializeMobile(original);

		Assert.Contains("\"experience\": \"1,234,567\"", json);
		Assert.Contains("\"aggroType\": \"protective\"", json);
		var roundTripped = GameDataSerializer.DeserializeMobile(json);
		Assert.Equal(1_234_567, roundTripped.Experience);
		Assert.Equal(AggroType.Protective, roundTripped.AggroType);
	}

	[Fact]
	public void MobileNullExperience_RoundTripsAsNull()
	{
		var original = new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Experience = null,
		};

		var json = GameDataSerializer.SerializeMobile(original);
		var roundTripped = GameDataSerializer.DeserializeMobile(json);

		Assert.Null(roundTripped.Experience);
	}

	[Fact]
	public void PlayerExperience_SerializesWithThousandsSeparatorsAndRoundTrips()
	{
		var original = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Experience = 12_345,
		};

		var json = GameDataSerializer.SerializePlayer(original);

		Assert.Contains("\"experience\": \"12,345\"", json);
		Assert.Equal(12_345, GameDataSerializer.DeserializePlayer(json).Experience);
	}
}
