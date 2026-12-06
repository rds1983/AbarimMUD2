namespace AbarimMUD.Model;

/// <summary>
/// A concrete item in the world, wrapping an <see cref="Item"/> definition. Whereas an
/// <see cref="Item"/> is the shared template, an instance is the individual object a
/// creature carries or wears.
/// </summary>
public sealed class ItemInstance
{
	public ItemInstance(Item definition)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
	}

	/// <summary>
	/// The item definition this instance represents. It starts as a stub holding only an id
	/// when loaded from disk and is replaced by the real definition during reference
	/// resolution.
	/// </summary>
	public Item Definition { get; set; }

	/// <summary>The name shown to players, for example "an iron sword".</summary>
	public string Name => Definition.ShortName;

	/// <summary>What the item is and where it is worn or how it is used.</summary>
	public ItemType Type => Definition.Type;

	/// <summary>
	/// True when <paramref name="keyword"/> is the start of one of this item's keywords,
	/// ignoring case.
	/// </summary>
	public bool MatchesKeyword(string keyword) => Definition.MatchesKeyword(keyword);

	/// <summary>
	/// True when this instance can be grouped together with <paramref name="other"/> in a
	/// stack. Instances count as the same item when they share the same definition; later
	/// distinctions (such as enchantments) will refine this.
	/// </summary>
	public bool IsSameAs(ItemInstance other)
	{
		ArgumentNullException.ThrowIfNull(other);

		return string.Equals(Definition.Id, other.Definition.Id, StringComparison.OrdinalIgnoreCase);
	}
}
