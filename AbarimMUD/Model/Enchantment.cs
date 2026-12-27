using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// An enchantment offered by an enchanter. Applied to an equipped item it adds a
/// <see cref="Name"/> suffix and grants its <see cref="Affects"/> while worn.
/// </summary>
public sealed class Enchantment
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public List<string> Keywords { get; set; } = new();

	public int EnchantmentStones { get; set; } = 4;

	public int Price { get; set; } = 1000;

	public Dictionary<ModifierType, int> Affects { get; set; } = new();

	/// <summary>Equipment types the enchantment may be applied to; empty means any.</summary>
	public List<ItemType> SlotTypes { get; set; } = new();

	/// <summary>Materials the enchantment may be applied to; empty means any.</summary>
	public List<string> Materials { get; set; } = new();

	[JsonIgnore]
	public bool HasSlotTypesFilters => SlotTypes is { Count: > 0 };

	[JsonIgnore]
	public bool HasMaterialsFilters => Materials is { Count: > 0 };

	public bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Keywords is not null
		&& Keywords.Any(k => k.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	public bool AllowsSlot(ItemType type) => !HasSlotTypesFilters || SlotTypes.Contains(type);

	public bool AllowsMaterial(string? material)
	{
		if (!HasMaterialsFilters)
			return true;

		return !string.IsNullOrWhiteSpace(material)
			&& Materials.Any(m => string.Equals(
				m.Trim(), material.Trim(), StringComparison.OrdinalIgnoreCase));
	}

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Enchantment id must not be empty.");

		if (!NameRules.IsValidIdentifier(Id))
			throw new GameDataException(
				$"Enchantment id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxIdentifierLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Enchantment '{Id}' must have a name.");

		if (Keywords is null || Keywords.Count == 0)
			throw new GameDataException($"Enchantment '{Id}' must have at least one keyword.");

		foreach (var keyword in Keywords)
		{
			if (string.IsNullOrWhiteSpace(keyword))
				throw new GameDataException($"Enchantment '{Id}' has a blank keyword.");
		}

		if (EnchantmentStones < 0)
			throw new GameDataException(
				$"Enchantment '{Id}' stone cost must be non-negative but was {EnchantmentStones}.");

		if (Price < 0)
			throw new GameDataException(
				$"Enchantment '{Id}' price must be non-negative but was {Price}.");

		if (Affects is null || Affects.Count == 0)
			throw new GameDataException($"Enchantment '{Id}' must grant at least one affect.");

		foreach (var (modifier, value) in Affects)
		{
			if (!Enum.IsDefined(modifier))
				throw new GameDataException(
					$"Enchantment '{Id}' has an unknown affect '{modifier}'.");

			if (value == 0)
				throw new GameDataException(
					$"Enchantment '{Id}' affect '{modifier}' must not be zero.");
		}

		if (SlotTypes is null)
			SlotTypes = new();

		foreach (var slot in SlotTypes)
		{
			if (!Enum.IsDefined(slot) || !slot.IsEquipment())
				throw new GameDataException(
					$"Enchantment '{Id}' has an invalid equipment slot '{slot}'.");
		}

		if (Materials is null)
			Materials = new();

		for (var i = 0; i < Materials.Count; i++)
		{
			Materials[i] = Materials[i]?.Trim() ?? string.Empty;
			if (Materials[i].Length == 0)
				throw new GameDataException($"Enchantment '{Id}' has a blank material.");
		}
	}
}
