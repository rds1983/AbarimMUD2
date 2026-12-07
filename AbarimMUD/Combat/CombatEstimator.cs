using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// How a hypothetical fight is expected to go. <see cref="WinChance"/> is the fraction of
/// simulated duels the attacker wins, 0 to 1. <see cref="AttackerHitpointsFraction"/> is the
/// average share of the attacker's starting hit points left when the dust settles (a loss
/// counts as zero), which says how costly a win would be. The two flags say whether each side
/// can hurt the other at all; when either is false the fight is not really a contest.
/// </summary>
public readonly record struct CombatEstimate(
	double WinChance,
	bool AttackerCanDamage,
	bool DefenderCanDamage,
	double AttackerHitpointsFraction);

/// <summary>
/// Predicts the outcome of a fight between two creatures without running it. Because combat
/// is random, it plays out many duels with the same rules as <see cref="Fight"/> and reports
/// the fraction the attacker wins. A seeded <see cref="Random"/> makes the result
/// reproducible; the default seed keeps a given match-up stable from one call to the next.
/// </summary>
public static class CombatEstimator
{
	/// <summary>The number of duels played when no trial count is given.</summary>
	public const int DefaultTrials = 2000;

	/// <summary>Stops a duel that somehow neither side can finish.</summary>
	private const int MaxRounds = 1000;

	/// <summary>
	/// Estimates how often <paramref name="attacker"/> would beat <paramref name="defender"/>
	/// from their current hit points, using <paramref name="trials"/> simulated fights.
	/// </summary>
	public static CombatEstimate Estimate(
		Creature attacker,
		Creature defender,
		int trials = DefaultTrials,
		Random? random = null)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(defender);

		if (trials < 1)
			throw new ArgumentOutOfRangeException(nameof(trials), "Trials must be positive.");

		var attackerStats = attacker.CreatureStats;
		var defenderStats = defender.CreatureStats;

		var attackerCanDamage = CanDamage(attackerStats, defenderStats);
		var defenderCanDamage = CanDamage(defenderStats, attackerStats);

		if (!attackerCanDamage && !defenderCanDamage)
			return new CombatEstimate(0.5, false, false, 0.0);
		if (!attackerCanDamage)
			return new CombatEstimate(0.0, false, true, 0.0);
		if (!defenderCanDamage)
			return new CombatEstimate(1.0, true, false, 1.0);

		var rng = random ?? new Random(0);
		var wins = 0;
		long totalRemaining = 0;
		for (var i = 0; i < trials; i++)
		{
			var remaining = Simulate(
				attackerStats, attacker.CurrentHitpoints,
				defenderStats, defender.CurrentHitpoints,
				rng);

			// Simulate returns the attacker's remaining hit points, or 0 when it lost.
			if (remaining > 0)
			{
				wins++;
				totalRemaining += remaining;
			}
		}

		var startHitpoints = Math.Max(1, attacker.CurrentHitpoints);
		var remainingFraction = totalRemaining / (double)trials / startHitpoints;
		return new CombatEstimate((double)wins / trials, true, true, remainingFraction);
	}

	/// <summary>
	/// True when <paramref name="attacker"/> can expect to deal at least some damage to
	/// <paramref name="defender"/>: it must have attacks, be able to hit, and not have all of
	/// its damage absorbed by the defender's damage reduction.
	/// </summary>
	private static bool CanDamage(CreatureStats attacker, CreatureStats defender)
	{
		foreach (var attack in attacker.Attacks)
		{
			for (var i = 0; i < attack.Count; i++)
			{
				if (HitChance(attack, defender.ArmorClass) <= 0)
					continue;

				var reduction = Math.Max(0, defender.DamageReduction - attack.Penetration);
				if (reduction >= 100)
					continue;

				if (attack.MaximumDamage > 0)
					return true;
			}
		}

		return false;
	}

	/// <summary>
	/// The exact hit chance from the combat rules: a 1d200 roll where 10 or less always
	/// misses, 190 or more always hits, and the rest must beat the armor class.
	/// </summary>
	private static double HitChance(Attack attack, int armorClass)
	{
		var hits = 0;
		for (var dice = 1; dice <= 200; dice++)
		{
			if (dice <= 10)
				continue;
			if (dice >= 190 || dice + attack.AttackBonus - 100 >= armorClass)
				hits++;
		}

		return (double)hits / 200;
	}

	/// <summary>
	/// Plays one duel and returns the attacker's remaining hit points, or 0 when it lost (or
	/// could not finish within <see cref="MaxRounds"/>). It mirrors <see cref="Fight"/>: the
	/// attacker gets an opening strike, then each round runs the attacker's first attack, all
	/// of the defender's attacks, and the attacker's remaining attacks.
	/// </summary>
	private static int Simulate(
		CreatureStats attacker,
		int attackerHitpoints,
		CreatureStats defender,
		int defenderHitpoints,
		Random random)
	{
		var attackerAttacks = Expand(attacker.Attacks);
		var defenderAttacks = Expand(defender.Attacks);

		// The opening strike the attacker makes before rounds begin.
		if (attackerAttacks.Count > 0)
		{
			defenderHitpoints -= Strike(attackerAttacks[0], defender, random);
			if (defenderHitpoints <= 0)
				return Math.Max(0, attackerHitpoints);
		}

		for (var round = 0; round < MaxRounds; round++)
		{
			// a) Attacker's first attack.
			if (attackerAttacks.Count > 0)
			{
				defenderHitpoints -= Strike(attackerAttacks[0], defender, random);
				if (defenderHitpoints <= 0)
					return Math.Max(0, attackerHitpoints);
			}

			// b) All of the defender's attacks.
			foreach (var attack in defenderAttacks)
			{
				attackerHitpoints -= Strike(attack, attacker, random);
				if (attackerHitpoints <= 0)
					return 0;
			}

			// c) The attacker's remaining attacks.
			for (var i = 1; i < attackerAttacks.Count; i++)
			{
				defenderHitpoints -= Strike(attackerAttacks[i], defender, random);
				if (defenderHitpoints <= 0)
					return Math.Max(0, attackerHitpoints);
			}

			if (attackerHitpoints <= 0)
				return 0;
		}

		return 0;
	}

	/// <summary>Resolves an attack, returning the damage it deals.</summary>
	private static int Strike(Attack attack, CreatureStats defender, Random random)
	{
		var dice = random.Next(1, 201);
		var hit = dice <= 10
			? false
			: dice >= 190 || dice + attack.AttackBonus - 100 >= defender.ArmorClass;
		if (!hit)
			return 0;

		var baseDamage = random.Next(attack.MinimumDamage, attack.MaximumDamage + 1);
		var reduction = Math.Max(0, defender.DamageReduction - attack.Penetration);
		return (int)Math.Round(baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);
	}

	/// <summary>Flattens the attack list, repeating each attack its <see cref="Attack.Count"/> times.</summary>
	private static List<Attack> Expand(IReadOnlyList<Attack> attacks)
	{
		var expanded = new List<Attack>();
		foreach (var attack in attacks)
		{
			for (var i = 0; i < attack.Count; i++)
				expanded.Add(attack);
		}

		return expanded;
	}
}
