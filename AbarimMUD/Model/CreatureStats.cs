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
		int backstabCount,
		int hitpointsRegenPercent,
		int manaRegenPercent,
		int movesRegenPercent,
		int hitpointsRegenAbsolute,
		int manaRegenAbsolute,
		int movesRegenAbsolute,
		IReadOnlyList<Attack> attacks)
	{
		ArgumentNullException.ThrowIfNull(attacks);

		MaxHitpoints = maxHitpoints;
		MaxMana = maxMana;
		MaxMoves = maxMoves;
		ArmorClass = armorClass;
		DamageReduction = damageReduction;
		BackstabCount = backstabCount;
		HitpointsRegenPercent = hitpointsRegenPercent;
		ManaRegenPercent = manaRegenPercent;
		MovesRegenPercent = movesRegenPercent;
		HitpointsRegenAbsolute = hitpointsRegenAbsolute;
		ManaRegenAbsolute = manaRegenAbsolute;
		MovesRegenAbsolute = movesRegenAbsolute;
		Attacks = attacks;
	}

	public int MaxHitpoints { get; }

	public int MaxMana { get; }

	public int MaxMoves { get; }

	public int ArmorClass { get; }

	/// <summary>Percentage of incoming damage the creature shrugs off, 0–100.</summary>
	public int DamageReduction { get; }

	/// <summary>How many backstab attempts the creature may make.</summary>
	public int BackstabCount { get; }

	/// <summary>Total percentage of natural hit points regenerated per minute.</summary>
	public int HitpointsRegenPercent { get; }

	/// <summary>Total percentage of natural mana regenerated per minute.</summary>
	public int ManaRegenPercent { get; }

	/// <summary>Total percentage of natural movement points regenerated per minute.</summary>
	public int MovesRegenPercent { get; }

	/// <summary>Flat hit points regenerated per minute, before the peace multiplier.</summary>
	public int HitpointsRegenAbsolute { get; }

	/// <summary>Flat mana regenerated per minute, before the peace multiplier.</summary>
	public int ManaRegenAbsolute { get; }

	/// <summary>Flat movement points regenerated per minute, before the peace multiplier.</summary>
	public int MovesRegenAbsolute { get; }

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

	/// <summary>
	/// Sums the modifiers of <paramref name="modifier"/> granted by <paramref name="skills"/>
	/// up to each skill's trained level.
	/// </summary>
	public static int SumSkillModifiers(IEnumerable<PlayerSkill> skills, ModifierType modifier)
	{
		ArgumentNullException.ThrowIfNull(skills);

		var total = 0;
		foreach (var playerSkill in skills)
		{
			var levels = playerSkill.Skill.Levels;
			var reached = Math.Clamp(playerSkill.Level, 0, levels.Count);
			for (var i = 0; i < reached; i++)
				total += levels[i].Modifiers.GetValueOrDefault(modifier);
		}

		return total;
	}
}
