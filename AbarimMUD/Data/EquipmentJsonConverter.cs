using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes <see cref="Equipment"/> as a map from slot name to item id, for example
/// <c>{ "head": "ironHelm", "weapon": "ironAxe" }</c>. Deserializing produces slots whose
/// items are stubs holding only the id; <see cref="Model.Game"/> resolves them to real
/// definitions.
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
			var id = reader.GetString();
			if (!string.IsNullOrWhiteSpace(id))
				equipment.SetResolved(slot, new ItemInstance(new Item { Id = id }));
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
			writer.WriteString(ToSlotName(slot), item.Definition.Id);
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
