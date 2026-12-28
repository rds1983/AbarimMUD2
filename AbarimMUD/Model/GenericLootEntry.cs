using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// One entry in the generic loot table: an item and the percentage chance it drops from
/// any mobile whose level falls within the entry's level range.
/// </summary>
public sealed class GenericLootEntry
{
	/// <summary>The item dropped, serialized as just its id.</summary>
	[JsonConverter(typeof(ItemRefConverter))]
	public Item Item { get; set; } = new();

	/// <summary>Percentage chance (0–100) that this item is dropped.</summary>
	public int Percentage { get; set; } = 100;

	/// <summary>Lowest mobile level the entry applies to, at least 1.</summary>
	public int MinimumLevel { get; set; } = 1;

	/// <summary>Highest mobile level the entry applies to, inclusive.</summary>
	public int MaximumLevel { get; set; } = int.MaxValue;

	/// <summary>True when a mobile of <paramref name="level"/> can roll this entry.</summary>
	public bool AppliesToLevel(int level) => level >= MinimumLevel && level <= MaximumLevel;

	public void Validate()
	{
		if (Item is null || string.IsNullOrWhiteSpace(Item.Id))
			throw new GameDataException("Generic loot entry must reference an item.");

		if (Percentage is < 0 or > 100)
			throw new GameDataException(
				$"Generic loot entry for '{Item.Id}' percentage must be between 0 and 100 but was {Percentage}.");

		if (MinimumLevel < 1)
			throw new GameDataException(
				$"Generic loot entry for '{Item.Id}' minimum level must be at least 1 but was {MinimumLevel}.");

		if (MaximumLevel < MinimumLevel)
			throw new GameDataException(
				$"Generic loot entry for '{Item.Id}' maximum level must be at least its minimum level ({MinimumLevel}) but was {MaximumLevel}.");
	}
}
