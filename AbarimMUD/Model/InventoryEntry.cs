namespace AbarimMUD.Model;

/// <summary>
/// One line of an <see cref="Inventory"/>: an item together with how many of it are held.
/// </summary>
public sealed class InventoryEntry
{
	internal InventoryEntry(ItemInstance item, int quantity)
	{
		Item = item;
		Quantity = quantity;
	}

	/// <summary>The item held (its definition plus any per-instance state).</summary>
	public ItemInstance Item { get; }

	/// <summary>How many of <see cref="Item"/> are held. Always positive in a live inventory.</summary>
	public int Quantity { get; private set; }

	internal void ChangeQuantity(int delta) => Quantity += delta;
}
