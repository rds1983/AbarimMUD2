using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

public sealed class ExitsJsonConverter : JsonConverter<Dictionary<Direction, Room>>
{
	private static readonly JsonNamingPolicy NamingPolicy = JsonNamingPolicy.CamelCase;

	public override Dictionary<Direction, Room> Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return new Dictionary<Direction, Room>();

		if (reader.TokenType != JsonTokenType.StartObject)
			throw new JsonException($"Expected an exits object but found {reader.TokenType}.");

		var exits = new Dictionary<Direction, Room>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				return exits;

			var directionName = reader.GetString()!;
			if (!Enum.TryParse<Direction>(directionName, ignoreCase: true, out var direction))
				throw new JsonException($"Unknown exit direction '{directionName}'.");

			reader.Read();
			var targetRoomId = reader.GetInt32();

			if (!exits.TryAdd(direction, new Room { Id = targetRoomId }))
				throw new JsonException($"Duplicate exit direction '{directionName}'.");
		}

		throw new JsonException("Unexpected end of exits object.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Dictionary<Direction, Room> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var (direction, target) in value)
		{
			writer.WritePropertyName(NamingPolicy.ConvertName(direction.ToString()));
			writer.WriteNumberValue(target.Id);
		}

		writer.WriteEndObject();
	}
}
