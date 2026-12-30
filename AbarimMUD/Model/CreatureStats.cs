namespace AbarimMUD.Model;

/// <summary>
/// A creature's derived combat statistics, computed from its base values and worn
/// equipment. These are cached on <see cref="Creature"/> and recomputed on demand after
/// anything that could change them (wearing or removing an item, gaining a level, ...).
/// </summary>
public sealed class CreatureStats
{
	public CreatureStats(
		int naturalHitpoints,
		int naturalMana,
		int naturalMoves,
		int maxHitpoints,
		int maxMana,
		int maxMoves,
		int armorClass,
		int damageReduction,
		int spellBonus,
		int healBonus,
		int backstabCount,
		int hitpointsRegenPercent,
		int manaRegenPercent,
		int movesRegenPercent,
		int hitpointsRegenAbsolute,
		int manaRegenAbsolute,
		int movesRegenAbsolute,
		int hitpointsRegenAbsolute2,
		int manaRegenAbsolute2,
		int movesRegenAbsolute2,
		IReadOnlyList<Attack> attacks)
	{
		ArgumentNullException.ThrowIfNull(attacks);

		NaturalHitpoints = naturalHitpoints;
		NaturalMana = naturalMana;
		NaturalMoves = naturalMoves;
		MaxHitpoints = maxHitpoints;
		MaxMana = maxMana;
		MaxMoves = maxMoves;
		ArmorClass = armorClass;
		DamageReduction = damageReduction;
		SpellBonus = spellBonus;
		HealBonus = healBonus;
		BackstabCount = backstabCount;
		HitpointsRegenPercent = hitpointsRegenPercent;
		ManaRegenPercent = manaRegenPercent;
		MovesRegenPercent = movesRegenPercent;
		HitpointsRegenAbsolute = hitpointsRegenAbsolute;
		ManaRegenAbsolute = manaRegenAbsolute;
		MovesRegenAbsolute = movesRegenAbsolute;
		HitpointsRegenAbsolute2 = hitpointsRegenAbsolute2;
		ManaRegenAbsolute2 = manaRegenAbsolute2;
		MovesRegenAbsolute2 = movesRegenAbsolute2;
		Attacks = attacks;
	}

	/// <summary>Natural maximum hit points, before equipment and skill modifiers.</summary>
	public int NaturalHitpoints { get; }

	/// <summary>Natural maximum mana, before equipment and skill modifiers.</summary>
	public int NaturalMana { get; }

	/// <summary>Natural maximum movement points, before equipment and skill modifiers.</summary>
	public int NaturalMoves { get; }

	/// <summary>Effective maximum hit points: natural value plus modifiers.</summary>
	public int MaxHitpoints { get; }

	/// <summary>Effective maximum mana: natural value plus modifiers.</summary>
	public int MaxMana { get; }

	/// <summary>Effective maximum movement points: natural value plus modifiers.</summary>
	public int MaxMoves { get; }

	public int ArmorClass { get; }

	/// <summary>Percentage of incoming damage the creature shrugs off, 0–100.</summary>
	public int DamageReduction { get; }

	/// <summary>Percentage increase to spell damage.</summary>
	public int SpellBonus { get; }

	/// <summary>Percentage increase to healing from healing spells.</summary>
	public int HealBonus { get; }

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

	/// <summary>Flat hit points regenerated per minute, added after the peace multiplier.</summary>
	public int HitpointsRegenAbsolute2 { get; }

	/// <summary>Flat mana regenerated per minute, added after the peace multiplier.</summary>
	public int ManaRegenAbsolute2 { get; }

	/// <summary>Flat movement points regenerated per minute, added after the peace multiplier.</summary>
	public int MovesRegenAbsolute2 { get; }

	public IReadOnlyList<Attack> Attacks { get; }

	/// <summary>
	/// Sums the worn effects and enchantments of <paramref name="equipment"/> for
	/// <paramref name="modifier"/>, across every worn item.
	/// </summary>
	public static int SumWornAffects(Equipment equipment, ModifierType modifier)
	{
		ArgumentNullException.ThrowIfNull(equipment);

		var total = 0;
		foreach (var item in equipment.WornItems)
		{
			total += item.Definition.WornAffects.GetValueOrDefault(modifier);
			if (item.Enchantment?.Affects is { } affects)
				total += affects.GetValueOrDefault(modifier);
		}

		return total;
	}

	/// <summary>
	/// The largest single worn effect or enchantment of <paramref name="modifier"/> across
	/// <paramref name="equipment"/> (not their sum), or 0 when none applies. Used by
	/// modifiers where a bigger value replaces rather than stacks (for example unarmed damage
	/// bounds).
	/// </summary>
	public static int MaxWornAffects(Equipment equipment, ModifierType modifier)
	{
		ArgumentNullException.ThrowIfNull(equipment);

		var max = 0;
		foreach (var item in equipment.WornItems)
		{
			max = Math.Max(max, item.Definition.WornAffects.GetValueOrDefault(modifier));
			if (item.Enchantment?.Affects is { } affects
				&& affects.TryGetValue(modifier, out var enchantmentValue))
			{
				max = Math.Max(max, enchantmentValue);
			}
		}

		return max;
	}

	/// <summary>
	/// The largest single modifier of <paramref name="modifier"/> granted by any reached level
	/// of <paramref name="skills"/> (not their sum), or 0 when none applies.
	/// </summary>
	public static int MaxSkillModifiers(IEnumerable<PlayerSkill> skills, ModifierType modifier)
	{
		ArgumentNullException.ThrowIfNull(skills);

		var max = 0;
		foreach (var playerSkill in skills)
		{
			var levels = playerSkill.Skill.Levels;
			var reached = Math.Clamp(playerSkill.Level, 0, levels.Count);
			for (var i = 0; i < reached; i++)
				max = Math.Max(max, levels[i].Modifiers.GetValueOrDefault(modifier));
		}

		return max;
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
