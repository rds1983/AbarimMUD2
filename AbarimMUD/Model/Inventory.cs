namespace AbarimMUD.Model;

/// <summary>
/// A collection of items a creature carries. Similar items (the same definition) are kept
/// in a single <see cref="InventoryEntry"/> whose quantity changes as items are added or
/// removed, rather than creating a new line per item.
/// </summary>
public sealed class Inventory
{
	private readonly List<InventoryEntry> _entries = new();

	/// <summary>Every line of the inventory, in the order the items were first added.</summary>
	public IReadOnlyList<InventoryEntry> Entries => _entries;

	/// <summary>How many of <paramref name="item"/> are held (0 when none).</summary>
	public int GetQuantity(ItemInstance item)
	{
		ArgumentNullException.ThrowIfNull(item);

		return _entries.FirstOrDefault(e => e.Item.IsSameAs(item))?.Quantity ?? 0;
	}

	/// <summary>
	/// Adds <paramref name="quantity"/> of <paramref name="item"/> to the inventory.
	/// <paramref name="quantity"/> may be negative to remove items. Items are grouped by
	/// definition, so an existing line's quantity is changed instead of a new line being
	/// added; a line that drops to zero or below is removed.
	/// </summary>
	public void Add(ItemInstance item, int quantity)
	{
		ArgumentNullException.ThrowIfNull(item);

		var entry = _entries.Find(e => e.Item.IsSameAs(item));

		if (entry is null)
		{
			if (quantity > 0)
				_entries.Add(new InventoryEntry(item, quantity));
			return;
		}

		entry.ChangeQuantity(quantity);
		if (entry.Quantity <= 0)
			_entries.Remove(entry);
	}

	/// <summary>Removes every line from the inventory.</summary>
	public void Clear() => _entries.Clear();

	/// <summary>
	/// Finds the carried item whose keywords start with <paramref name="keyword"/>,
	/// ignoring case, or <c>null</c> when nothing matches.
	/// </summary>
	public ItemInstance? Find(string keyword) =>
		_entries.FirstOrDefault(e => e.Item.MatchesKeyword(keyword))?.Item;
}
