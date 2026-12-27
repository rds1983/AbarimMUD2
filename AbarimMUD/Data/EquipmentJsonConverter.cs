using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes <see cref="Equipment"/> as a map from slot name to item id, for example
/// <c>{ "head": "ironHelm", "weapon": "ironAxe" }</c>. An enchanted item is written as
/// <c>{ "item": id, "enchantment": id }</c> instead of a plain id. Deserializing produces
/// slots whose items are stubs holding only ids; <see cref="Model.Game"/> resolves them.
/// </summary>
public sealed class EquipmentJsonConverter : JsonConverter<Equipment>
{
	public override Equipment Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return new Equipment();

		if (reader.TokenType != JsonTokenType.StartObject)
			throw new JsonException("Expected an object of equipment slots.");

		var equipment = new Equipment();

		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				return equipment;

			var slotName = reader.GetString();
			var slot = ParseSlot(slotName);

			reader.Read();
			string? id = null;
			string? enchantmentId = null;
			if (reader.TokenType == JsonTokenType.String)
			{
				id = reader.GetString();
			}
			else if (reader.TokenType == JsonTokenType.StartObject)
			{
				while (reader.Read())
				{
					if (reader.TokenType == JsonTokenType.EndObject)
						break;

					var propertyName = reader.GetString();
					reader.Read();
					if (string.Equals(propertyName, "item", StringComparison.OrdinalIgnoreCase))
						id = reader.GetString();
					else if (string.Equals(propertyName, "enchantment", StringComparison.OrdinalIgnoreCase))
						enchantmentId = reader.GetString();
					else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
						reader.Skip();
				}
			}
			else
			{
				throw new JsonException(
					$"Equipment slot '{slotName}' must be an item id or an object.");
			}

			if (!string.IsNullOrWhiteSpace(id))
			{
				var instance = new ItemInstance(new Item { Id = id });
				if (!string.IsNullOrWhiteSpace(enchantmentId))
					instance.Enchantment = new Enchantment { Id = enchantmentId };
				equipment.SetResolved(slot, instance);
			}
		}

		throw new JsonException("Unexpected end of equipment object.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Equipment value,
		JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var (slot, item) in value.Slots)
		{
			writer.WritePropertyName(ToSlotName(slot));
			if (item.Enchantment is null)
			{
				writer.WriteStringValue(item.Definition.Id);
				continue;
			}

			writer.WriteStartObject();
			writer.WriteString("item", item.Definition.Id);
			writer.WriteString("enchantment", item.Enchantment.Id);
			writer.WriteEndObject();
		}

		writer.WriteEndObject();
	}

	/// <summary>
	/// The JSON slot name for an equipment <see cref="ItemType"/>, for example
	/// <c>EquipmentHead</c> becomes <c>head</c>.
	/// </summary>
	private static string ToSlotName(ItemType slot)
	{
		var name = slot.ToString();
		const string prefix = "Equipment";
		if (name.StartsWith(prefix, StringComparison.Ordinal))
			name = name[prefix.Length..];

		return char.ToLowerInvariant(name[0]) + name[1..];
	}

	/// <summary>
	/// Parses a slot name written as either <c>head</c> or <c>EquipmentHead</c>, rejecting
	/// non-equipment types such as <c>potion</c>.
	/// </summary>
	private static ItemType ParseSlot(string? slotName)
	{
		if (!string.IsNullOrWhiteSpace(slotName))
		{
			var name = slotName.StartsWith("Equipment", StringComparison.OrdinalIgnoreCase)
				? slotName
				: "Equipment" + char.ToUpperInvariant(slotName[0]) + slotName[1..];

			if (Enum.TryParse<ItemType>(name, ignoreCase: true, out var slot) && slot.IsEquipment())
				return slot;
		}

		throw new JsonException($"Unknown equipment slot '{slotName}'.");
	}
}
