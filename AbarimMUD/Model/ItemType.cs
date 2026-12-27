namespace AbarimMUD.Model;

/// <summary>
/// What an item is and where it can be worn or how it is used.
/// </summary>
public enum ItemType
{
	EquipmentLight,
	EquipmentFinger,
	EquipmentNeck,
	EquipmentHead,
	EquipmentCloak,
	EquipmentBody,
	EquipmentLegs,
	EquipmentFeet,
	EquipmentArms,
	EquipmentHands,
	EquipmentWaist,
	EquipmentWeapon,
	EquipmentShield,
	Potion,
	Scroll,
	AlchemicalComponent,
	CraftingMaterial,
	Enchant1,
	Enchant2,
	Enchant3,
	Enchant4,
	Enchant5,
}

public static class ItemTypeExtensions
{
	/// <summary>True when the type is worn equipment (rather than a consumable, component or stone).</summary>
	public static bool IsEquipment(this ItemType type) => type switch
	{
		ItemType.Potion
			or ItemType.Scroll
			or ItemType.AlchemicalComponent
			or ItemType.CraftingMaterial
			or ItemType.Enchant1
			or ItemType.Enchant2
			or ItemType.Enchant3
			or ItemType.Enchant4
			or ItemType.Enchant5 => false,
		_ => true,
	};

	/// <summary>The enchantment stone item type required for <paramref name="enchantmentTier"/>.</summary>
	public static ItemType ToEnchantmentItemType(this int enchantmentTier) => enchantmentTier switch
	{
		1 => ItemType.Enchant1,
		2 => ItemType.Enchant2,
		3 => ItemType.Enchant3,
		4 => ItemType.Enchant4,
		5 => ItemType.Enchant5,
		_ => throw new ArgumentOutOfRangeException(
			nameof(enchantmentTier),
			enchantmentTier,
			"Enchantment tier must be between 1 and 5."),
	};

	/// <summary>The display name of a slot, for example <c>EquipmentHead</c> becomes <c>head</c>.</summary>
	public static string DisplayName(this ItemType type)
	{
		var name = type.ToString();
		const string prefix = "Equipment";
		return name.StartsWith(prefix, StringComparison.Ordinal)
			? name[prefix.Length..].ToLowerInvariant()
			: name.ToLowerInvariant();
	}
}
