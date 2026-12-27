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

	/// <summary>Flat bonus to attack rolls, applied whether wielding a weapon or unarmed.</summary>
	AttackBonus,

	/// <summary>Flat bonus to damage, applied whether wielding a weapon or unarmed.</summary>
	Damage,

	/// <summary>Extra attacks per round with whatever the creature attacks with.</summary>
	AttacksCount,

	/// <summary>Flat bonus to a weapon's attack bonus (only while wielding a weapon).</summary>
	WeaponAttackBonus,

	/// <summary>Flat bonus to a weapon's damage (only while wielding a weapon).</summary>
	WeaponDamage,

	/// <summary>Extra attacks per round with a weapon (only while wielding a weapon).</summary>
	WeaponAttacksCount,

	/// <summary>Flat bonus to unarmed (martial arts) attack bonus (only while unarmed).</summary>
	MartialArtsAttackBonus,

	/// <summary>Flat bonus to unarmed (martial arts) damage (only while unarmed).</summary>
	MartialArtsDamage,

	/// <summary>Extra unarmed attacks per round (only while unarmed).</summary>
	MartialArtsAttacksCount,

	/// <summary>Extra percentage of natural hit points regenerated per minute.</summary>
	HitpointsRegenPercent,

	/// <summary>Extra percentage of natural mana regenerated per minute.</summary>
	ManaRegenPercent,

	/// <summary>Extra percentage of natural movement points regenerated per minute.</summary>
	MovesRegenPercent,

	/// <summary>Flat hit points regenerated per minute, before the peace multiplier.</summary>
	HitpointsRegenAbsolute,

	/// <summary>Flat mana regenerated per minute, before the peace multiplier.</summary>
	ManaRegenAbsolute,

	/// <summary>Flat movement points regenerated per minute, before the peace multiplier.</summary>
	MovesRegenAbsolute,

	/// <summary>Flat hit points regenerated per minute, added after the peace multiplier.</summary>
	HitpointsRegenAbsolute2,

	/// <summary>Flat mana regenerated per minute, added after the peace multiplier.</summary>
	ManaRegenAbsolute2,

	/// <summary>Flat movement points regenerated per minute, added after the peace multiplier.</summary>
	MovesRegenAbsolute2,

	/// <summary>Percentage increase to spell damage.</summary>
	SpellBonus,

	/// <summary>Percentage increase to healing from healing spells.</summary>
	HealBonus,

	/// <summary>Extra backstab attacks per round.</summary>
	BackstabCount,

	/// <summary>
	/// Minimum unarmed damage. Unlike additive modifiers, the largest value among the base
	/// damage and all sources is used.
	/// </summary>
	MartialArtsMinimumDamage,

	/// <summary>
	/// Maximum unarmed damage. Unlike additive modifiers, the largest value among the base
	/// damage and all sources is used.
	/// </summary>
	MartialArtsMaximumDamage,
}
