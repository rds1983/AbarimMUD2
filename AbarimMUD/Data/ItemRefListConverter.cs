using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a list of <see cref="Item"/> references as an array of ids. Deserializing
/// produces stubs holding only their ids, which <see cref="Model.Game"/> later resolves to
/// the real items.
/// </summary>
public sealed class ItemRefListConverter : JsonConverter<List<Item>>
{
	public override List<Item>? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("Expected an array of item ids.");

		var items = new List<Item>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				return items;

			var id = reader.GetString();
			if (!string.IsNullOrWhiteSpace(id))
				items.Add(new Item { Id = id });
		}

		throw new JsonException("Unexpected end of item id array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		List<Item> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var item in value)
			writer.WriteStringValue(item.Id);
		writer.WriteEndArray();
	}
}
