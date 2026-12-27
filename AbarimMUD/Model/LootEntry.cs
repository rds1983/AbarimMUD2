using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// One entry in a mobile's loot list: an item and the percentage chance it drops when a
/// player kills the mobile.
/// </summary>
public sealed class LootEntry
{
	/// <summary>The item dropped, serialized as just its id.</summary>
	[JsonConverter(typeof(ItemRefConverter))]
	public Item Item { get; set; } = new();

	/// <summary>Percentage chance (0–100) that this item is dropped.</summary>
	public int Percentage { get; set; } = 100;

	public void Validate()
	{
		if (Item is null || string.IsNullOrWhiteSpace(Item.Id))
			throw new GameDataException("Loot entry must reference an item.");

		if (Percentage is < 0 or > 100)
			throw new GameDataException(
				$"Loot entry for '{Item.Id}' percentage must be between 0 and 100 but was {Percentage}.");
	}
}
