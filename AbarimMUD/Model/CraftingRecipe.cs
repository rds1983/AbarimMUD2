using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// One crafting option a shopkeeper offers: the item produced, the components consumed and
/// the gold charged.
/// </summary>
public sealed class CraftingRecipe
{
	/// <summary>The item produced, serialized as just its id.</summary>
	[JsonConverter(typeof(ItemRefConverter))]
	public Item Result { get; set; } = new();

	/// <summary>Items consumed by the recipe.</summary>
	[JsonConverter(typeof(InventoryJsonConverter))]
	public Inventory Components { get; set; } = new();

	/// <summary>Gold charged to make the item.</summary>
	public int Price { get; set; }

	public void Validate()
	{
		if (Result is null || string.IsNullOrWhiteSpace(Result.Id))
			throw new GameDataException("Crafting recipe must name a result item.");

		if (Components is null)
			Components = new();

		foreach (var entry in Components.Entries)
		{
			if (string.IsNullOrWhiteSpace(entry.Item.Definition.Id))
				throw new GameDataException(
					$"Crafting recipe for '{Result.Id}' has a blank component item id.");
		}

		if (Price < 0)
			throw new GameDataException(
				$"Crafting recipe for '{Result.Id}' price must be non-negative but was {Price}.");
	}
}
