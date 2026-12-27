using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes an <see cref="Inventory"/> as a list of <c>{ "item": id, "quantity": n }</c>
/// entries. Deserializing produces entries whose items are stubs holding only the id;
/// <see cref="Model.Game"/> resolves them to real definitions.
/// </summary>
public sealed class InventoryJsonConverter : JsonConverter<Inventory>
{
	private sealed class Entry
	{
		public string Item { get; set; } = string.Empty;

		public int Quantity { get; set; }

		public string? Enchantment { get; set; }
	}

	public override Inventory Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return new Inventory();

		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("Expected an array of inventory entries.");

		var inventory = new Inventory();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				return inventory;

			var entry = JsonSerializer.Deserialize<Entry>(ref reader, options)
				?? throw new JsonException("Inventory entry was empty.");

			if (!string.IsNullOrWhiteSpace(entry.Item) && entry.Quantity > 0)
			{
				var instance = new ItemInstance(new Item { Id = entry.Item });
				if (!string.IsNullOrWhiteSpace(entry.Enchantment))
					instance.Enchantment = new Enchantment { Id = entry.Enchantment };
				inventory.Add(instance, entry.Quantity);
			}
		}

		throw new JsonException("Unexpected end of inventory array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Inventory value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var entry in value.Entries)
		{
			writer.WriteStartObject();
			writer.WriteString("item", entry.Item.Definition.Id);
			writer.WriteNumber("quantity", entry.Quantity);
			if (entry.Item.Enchantment is not null)
				writer.WriteString("enchantment", entry.Item.Enchantment.Id);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();
	}
}
