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

	/// <summary>
	/// The enchantment applied to this instance, or <c>null</c> when it is unenchanted.
	/// Like <see cref="Definition"/> it starts as an id-only stub when loaded.
	/// </summary>
	public Enchantment? Enchantment { get; set; }

	/// <summary>The item's base name without any enchantment suffix.</summary>
	public string JustName => Definition.ShortName;

	/// <summary>
	/// The name shown to players, for example "an iron sword" or "an iron sword of accuracy".
	/// </summary>
	public string Name =>
		Enchantment is null ? Definition.ShortName : $"{Definition.ShortName} of {Enchantment.Name}";

	/// <summary>What the item is and where it is worn or how it is used.</summary>
	public ItemType Type => Definition.Type;

	/// <summary>
	/// True when <paramref name="keyword"/> is the start of one of this item's keywords,
	/// ignoring case.
	/// </summary>
	public bool MatchesKeyword(string keyword) => Definition.MatchesKeyword(keyword);

	/// <summary>
	/// True when this instance can be grouped together with <paramref name="other"/> in a
	/// stack. Instances count as the same item when they share the same definition and the
	/// same enchantment (or both are unenchanted).
	/// </summary>
	public bool IsSameAs(ItemInstance other)
	{
		ArgumentNullException.ThrowIfNull(other);

		if (!string.Equals(Definition.Id, other.Definition.Id, StringComparison.OrdinalIgnoreCase))
			return false;

		if (Enchantment is null)
			return other.Enchantment is null;

		if (other.Enchantment is null)
			return false;

		return string.Equals(Enchantment.Id, other.Enchantment.Id, StringComparison.OrdinalIgnoreCase);
	}
}
