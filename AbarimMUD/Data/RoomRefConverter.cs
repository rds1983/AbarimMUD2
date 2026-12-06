using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="Room"/> reference as just its numeric id. Deserializing produces
/// a stub holding only the id, which the loader resolves to the real room.
/// </summary>
public sealed class RoomRefConverter : JsonConverter<Room>
{
	public override Room? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		return new Room { Id = reader.GetInt32() };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Room value,
		JsonSerializerOptions options)
	{
		writer.WriteNumberValue(value.Id);
	}
}
