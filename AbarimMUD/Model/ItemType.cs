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
}

public static class ItemTypeExtensions
{
	/// <summary>True when the type is worn equipment (rather than a potion or scroll).</summary>
	public static bool IsEquipment(this ItemType type) => type switch
	{
		ItemType.Potion or ItemType.Scroll => false,
		_ => true,
	};
}
