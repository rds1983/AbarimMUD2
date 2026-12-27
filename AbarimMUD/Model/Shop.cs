using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A shop's stock. Unlimited items are always for sale; limited items live in the
/// shopkeeper's <see cref="MobileInstance.ShopInventory"/> and change as players buy and sell.
/// Item types list what the shopkeeper buys from players.
/// </summary>
public sealed class Shop
{
	/// <summary>Symbolic id such as <c>smithy</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Items the shop has an unlimited quantity of.</summary>
	[JsonConverter(typeof(ItemRefListConverter))]
	public List<Item> UnlimitedItems { get; set; } = new();

	/// <summary>Initial stock of limited items, copied into each shopkeeper instance.</summary>
	[JsonConverter(typeof(InventoryJsonConverter))]
	public Inventory LimitedItems { get; set; } = new();

	/// <summary>
	/// Item types the shopkeeper will buy from players. When <c>null</c>, the shopkeeper buys
	/// any item type; an empty set buys nothing.
	/// </summary>
	public HashSet<ItemType>? ItemTypes { get; set; }

	/// <summary>
	/// Items the shopkeeper can craft through the <c>make</c> command. Components and gold
	/// price come from each item's <see cref="Item.CraftingComponents"/> and
	/// <see cref="Item.CraftingPrice"/>.
	/// </summary>
	[JsonConverter(typeof(ItemRefListConverter))]
	public List<Item> Crafting { get; set; } = new();

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Shop id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Shop id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (UnlimitedItems is null)
			UnlimitedItems = new();

		var unlimitedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in UnlimitedItems)
		{
			if (item is null || string.IsNullOrWhiteSpace(item.Id))
				throw new GameDataException($"Shop '{Id}' has a blank unlimited item id.");

			if (!unlimitedIds.Add(item.Id))
				throw new GameDataException(
					$"Shop '{Id}' lists unlimited item '{item.Id}' more than once.");
		}

		if (LimitedItems is null)
			LimitedItems = new();

		foreach (var entry in LimitedItems.Entries)
		{
			if (string.IsNullOrWhiteSpace(entry.Item.Definition.Id))
				throw new GameDataException($"Shop '{Id}' has a blank limited item id.");
		}

		if (ItemTypes is not null)
		{
			foreach (var type in ItemTypes)
			{
				if (!Enum.IsDefined(type))
					throw new GameDataException($"Shop '{Id}' has an unknown item type '{type}'.");
			}
		}

		if (Crafting is null)
			Crafting = new();

		var craftingIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in Crafting)
		{
			if (item is null || string.IsNullOrWhiteSpace(item.Id))
				throw new GameDataException($"Shop '{Id}' has a blank crafting item id.");

			if (!craftingIds.Add(item.Id))
				throw new GameDataException(
					$"Shop '{Id}' lists crafting item '{item.Id}' more than once.");
		}
	}
}
