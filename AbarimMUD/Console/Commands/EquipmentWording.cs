using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// The flavour text shown when a player puts on or takes off an item. The verb depends on
/// the slot, so a weapon is wielded, boots are stepped into, a helm is placed on the head,
/// and so on. <c>name</c> is the item's display name including its article (for example
/// <c>an iron axe</c>).
/// </summary>
public static class EquipmentWording
{
	/// <summary>The message shown when the player wears <paramref name="name"/>.</summary>
	public static string Wear(ItemType type, string name) => type switch
	{
		ItemType.EquipmentLight => $"You light {name}.",
		ItemType.EquipmentFinger => $"You slip {name} onto your finger.",
		ItemType.EquipmentNeck => $"You fasten {name} around your neck.",
		ItemType.EquipmentHead => $"You place {name} on your head.",
		ItemType.EquipmentCloak => $"You drape {name} over your shoulders.",
		ItemType.EquipmentBody => $"You strap on {name}.",
		ItemType.EquipmentLegs => $"You pull on {name}.",
		ItemType.EquipmentFeet => $"You step into {name}.",
		ItemType.EquipmentArms => $"You buckle on {name}.",
		ItemType.EquipmentHands => $"You pull on {name}.",
		ItemType.EquipmentWaist => $"You buckle {name} around your waist.",
		ItemType.EquipmentWeapon => $"You pick up and wield {name}.",
		ItemType.EquipmentShield => $"You strap {name} to your arm.",
		_ => $"You wear {name}.",
	};

	/// <summary>The message shown when the player removes <paramref name="name"/>.</summary>
	public static string Remove(ItemType type, string name) => type switch
	{
		ItemType.EquipmentLight => $"You extinguish {name}.",
		ItemType.EquipmentFinger => $"You slip {name} off your finger.",
		ItemType.EquipmentNeck => $"You unfasten {name}.",
		ItemType.EquipmentHead => $"You take off {name}.",
		ItemType.EquipmentCloak => $"You remove {name} from your shoulders.",
		ItemType.EquipmentBody => $"You take off {name}.",
		ItemType.EquipmentLegs => $"You pull off {name}.",
		ItemType.EquipmentFeet => $"You step out of {name}.",
		ItemType.EquipmentArms => $"You unbuckle {name}.",
		ItemType.EquipmentHands => $"You pull off {name}.",
		ItemType.EquipmentWaist => $"You unfasten {name}.",
		ItemType.EquipmentWeapon => $"You put away {name}.",
		ItemType.EquipmentShield => $"You take {name} from your arm.",
		_ => $"You remove {name}.",
	};
}
