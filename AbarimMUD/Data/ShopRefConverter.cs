using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>Serializes a shop reference as just its id; deserializing produces an id stub.</summary>
public sealed class ShopRefConverter : JsonConverter<Shop>
{
	public override Shop Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null!;

		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("Expected a shop id string.");

		var id = reader.GetString();
		if (string.IsNullOrWhiteSpace(id))
			throw new JsonException("Shop id must not be blank.");

		return new Shop { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Shop value,
		JsonSerializerOptions options)
	{
		ArgumentNullException.ThrowIfNull(value);
		writer.WriteStringValue(value.Id);
	}
}
