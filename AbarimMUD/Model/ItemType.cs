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
}

public static class ItemTypeExtensions
{
	/// <summary>True when the type is worn equipment (rather than a consumable or component).</summary>
	public static bool IsEquipment(this ItemType type) => type switch
	{
		ItemType.Potion or ItemType.Scroll or ItemType.AlchemicalComponent or ItemType.CraftingMaterial => false,
		_ => true,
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
