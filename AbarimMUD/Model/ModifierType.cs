namespace AbarimMUD.Model;

/// <summary>
/// A value an equipped item can modify. Used as the key of an item's
/// <see cref="Item.WornAffects"/>.
/// </summary>
public enum ModifierType
{
	Hitpoints,
	Mana,
	Moves,
	ArmorClass,
	DamageReduction,
	AttackBonus,
	Damage,
}
