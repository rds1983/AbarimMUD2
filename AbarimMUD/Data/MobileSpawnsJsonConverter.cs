using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Reads a room's <c>mobileSpawns</c> array (a list of mobile ids) into
/// <see cref="MobileSpawnSlot"/>s holding stub mobiles, and writes them back as id strings.
/// </summary>
public sealed class MobileSpawnsJsonConverter : JsonConverter<List<MobileSpawnSlot>>
{
	public override List<MobileSpawnSlot> Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return new List<MobileSpawnSlot>();

		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException($"Expected a mobileSpawns array but found {reader.TokenType}.");

		var slots = new List<MobileSpawnSlot>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				return slots;

			var id = reader.GetString();
			if (string.IsNullOrWhiteSpace(id))
				throw new JsonException("Mobile spawn id must not be blank.");

			slots.Add(new MobileSpawnSlot { Mobile = new Mobile { Id = id } });
		}

		throw new JsonException("Unexpected end of mobileSpawns array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		List<MobileSpawnSlot> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var slot in value)
			writer.WriteStringValue(slot.Mobile.Id);
		writer.WriteEndArray();
	}
}
