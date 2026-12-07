using AbarimMUD.Console.Commands;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class EquipmentWordingTests
{
	[Theory]
	[InlineData(ItemType.EquipmentWeapon, "an iron axe", "You pick up and wield an iron axe.", "You put away an iron axe.")]
	[InlineData(ItemType.EquipmentFeet, "a pair of iron-shod boots", "You step into a pair of iron-shod boots.", "You step out of a pair of iron-shod boots.")]
	[InlineData(ItemType.EquipmentHead, "an iron helm", "You place an iron helm on your head.", "You take off an iron helm.")]
	[InlineData(ItemType.EquipmentHands, "a pair of iron gauntlets", "You pull on a pair of iron gauntlets.", "You pull off a pair of iron gauntlets.")]
	[InlineData(ItemType.EquipmentShield, "an iron shield", "You strap an iron shield to your arm.", "You take an iron shield from your arm.")]
	[InlineData(ItemType.EquipmentFinger, "a silver ring", "You slip a silver ring onto your finger.", "You slip a silver ring off your finger.")]
	public void WearAndRemove_MatchTheSlot(
		ItemType type,
		string name,
		string expectedWear,
		string expectedRemove)
	{
		Assert.Equal(expectedWear, EquipmentWording.Wear(type, name));
		Assert.Equal(expectedRemove, EquipmentWording.Remove(type, name));
	}
}
