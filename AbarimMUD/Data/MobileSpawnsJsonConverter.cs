using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Reads a room's <c>mobileSpawns</c> array into <see cref="MobileSpawnSlot"/>s. A string
/// names a global mobile; a number names an area mobile. Writes them back in the same form.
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

			switch (reader.TokenType)
			{
				case JsonTokenType.String:
					var id = reader.GetString();
					if (string.IsNullOrWhiteSpace(id))
						throw new JsonException("Mobile spawn id must not be blank.");
					slots.Add(new MobileSpawnSlot { MobileId = id });
					break;

				case JsonTokenType.Number:
					if (!reader.TryGetInt32(out var areaMobileId) || areaMobileId < 1)
						throw new JsonException("Area mobile spawn id must be a positive integer.");
					slots.Add(new MobileSpawnSlot { AreaMobileId = areaMobileId });
					break;

				default:
					throw new JsonException(
						"Mobile spawns must be global mobile ids (strings) or area mobile ids (numbers).");
			}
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
		{
			if (slot.MobileId is { } mobileId)
				writer.WriteStringValue(mobileId);
			else if (slot.AreaMobileId is { } areaMobileId)
				writer.WriteNumberValue(areaMobileId);
			else
				throw new JsonException("A mobile spawn must name a global or area mobile.");
		}
		writer.WriteEndArray();
	}
}
