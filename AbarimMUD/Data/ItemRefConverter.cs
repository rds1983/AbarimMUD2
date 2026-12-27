using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes an item reference as just its id. Deserializing produces a stub holding only
/// the id, which <see cref="Model.Game"/> later resolves to the real item.
/// </summary>
public sealed class ItemRefConverter : JsonConverter<Item>
{
	public override Item Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null!;

		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("Expected an item id string.");

		var id = reader.GetString();
		if (string.IsNullOrWhiteSpace(id))
			throw new JsonException("Item id must not be blank.");

		return new Item { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Item value,
		JsonSerializerOptions options)
	{
		ArgumentNullException.ThrowIfNull(value);
		writer.WriteStringValue(value.Id);
	}
}
