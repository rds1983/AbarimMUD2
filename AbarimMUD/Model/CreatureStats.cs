namespace AbarimMUD.Model;

/// <summary>
/// A creature's derived combat statistics, computed from its base values and worn
/// equipment. These are cached on <see cref="Creature"/> and recomputed on demand after
/// anything that could change them (wearing or removing an item, gaining a level, ...).
/// </summary>
public sealed class CreatureStats
{
	public CreatureStats(
		int maxHitpoints,
		int maxMana,
		int maxMoves,
		int armorClass,
		int damageReduction,
		IReadOnlyList<Attack> attacks)
	{
		ArgumentNullException.ThrowIfNull(attacks);

		MaxHitpoints = maxHitpoints;
		MaxMana = maxMana;
		MaxMoves = maxMoves;
		ArmorClass = armorClass;
		DamageReduction = damageReduction;
		Attacks = attacks;
	}

	public int MaxHitpoints { get; }

	public int MaxMana { get; }

	public int MaxMoves { get; }

	public int ArmorClass { get; }

	/// <summary>Percentage of incoming damage the creature shrugs off, 0–100.</summary>
	public int DamageReduction { get; }

	public IReadOnlyList<Attack> Attacks { get; }

	/// <summary>
	/// Sums the worn effects of <paramref name="equipment"/> for <paramref name="modifier"/>,
	/// across every worn item.
	/// </summary>
	public static int SumWornAffects(Equipment equipment, ModifierType modifier)
	{
		ArgumentNullException.ThrowIfNull(equipment);

		var total = 0;
		foreach (var item in equipment.WornItems)
			total += item.Definition.WornAffects.GetValueOrDefault(modifier);

		return total;
	}
}
