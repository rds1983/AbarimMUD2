using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// A fight between two creatures. It resolves in rounds: the attacker's first attack, then
/// all of the target's attacks, then the attacker's remaining attacks. The fight is over as
/// soon as either creature runs out of hit points. Combat is reported as a stream of
/// <see cref="FightEvent"/>s which each recipient renders for itself.
/// </summary>
public sealed class Fight
{
	public Fight(Creature attacker, Creature target)
	{
		Attacker = attacker ?? throw new ArgumentNullException(nameof(attacker));
		Target = target ?? throw new ArgumentNullException(nameof(target));
	}

	/// <summary>The creature that started the fight.</summary>
	public Creature Attacker { get; }

	/// <summary>The creature being attacked.</summary>
	public Creature Target { get; }

	/// <summary>When the last round ran (or when the fight started).</summary>
	public DateTime LastRound { get; set; }

	/// <summary>True once one of the creatures is out of hit points.</summary>
	public bool IsOver => !Attacker.IsAlive || !Target.IsAlive;

	/// <summary>
	/// Resolves the fight's initiation: the attacker's first attack. If that kills the target
	/// the fight is over immediately.
	/// </summary>
	public void RunOpeningRound(Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(onEvent);

		AttackOnce(Attacker, Target, onEvent);
		if (IsOver)
			FinishOver(onEvent);
	}

	/// <summary>Runs one round of the fight in the prescribed order.</summary>
	public void RunRound(Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(onEvent);

		// a) Attacker's first attack.
		AttackOnce(Attacker, Target, onEvent);
		if (IsOver)
		{
			FinishOver(onEvent);
			return;
		}

		// b) All target attacks.
		AttackAll(Target, Attacker, onEvent);
		if (IsOver)
		{
			FinishOver(onEvent);
			return;
		}

		// c) Remaining attacker attacks (everything after its first).
		AttackRest(Attacker, Target, onEvent);
		if (IsOver)
			FinishOver(onEvent);
	}

	/// <summary>Reports the death of whichever creature died and its consequences.</summary>
	private void FinishOver(Action<FightEvent> onEvent)
	{
		if (!Target.IsAlive)
			Finish(Target, Attacker, onEvent);
		else if (!Attacker.IsAlive)
			Finish(Attacker, Target, onEvent);
	}

	/// <summary>
	/// Reports that the fight has ended because someone died. A dead mobile is taken out of
	/// the world (so a later area repop restores it) and buried; a dead player just ends the
	/// fight.
	/// </summary>
	private static void Finish(Creature dead, Creature killer, Action<FightEvent> onEvent)
	{
		onEvent(new FightEvent(FightEventKind.Death, killer, dead, default, 0));

		if (dead is MobileInstance mobile)
		{
			GameContext.Game.RemoveMobile(mobile);
			onEvent(new FightEvent(FightEventKind.Bury, killer, dead, default, 0));
		}
	}

	private static void AttackAll(Creature attacker, Creature defender, Action<FightEvent> onEvent)
	{
		foreach (var attack in attacker.CreatureStats.Attacks)
		{
			for (var i = 0; i < attack.Count; i++)
				ResolveAttack(attacker, defender, attack, onEvent);
		}
	}

	private static void AttackRest(Creature attacker, Creature defender, Action<FightEvent> onEvent)
	{
		var first = true;
		foreach (var attack in attacker.CreatureStats.Attacks)
		{
			for (var i = 0; i < attack.Count; i++)
			{
				if (first)
				{
					first = false;
					continue;
				}

				ResolveAttack(attacker, defender, attack, onEvent);
			}
		}
	}

	private static void AttackOnce(Creature attacker, Creature defender, Action<FightEvent> onEvent)
	{
		var attack = attacker.CreatureStats.Attacks.FirstOrDefault();
		if (attack is not null)
			ResolveAttack(attacker, defender, attack, onEvent);
	}

	private static void ResolveAttack(
		Creature attacker,
		Creature defender,
		Attack attack,
		Action<FightEvent> onEvent)
	{
		if (!attacker.IsAlive || !defender.IsAlive)
			return;

		if (!RollsHit(attack, defender.CreatureStats.ArmorClass))
		{
			onEvent(new FightEvent(FightEventKind.Miss, attacker, defender, attack.AttackType, 0));
			return;
		}

		var baseDamage = Random.Shared.Next(attack.MinimumDamage, attack.MaximumDamage + 1);
		var reduction = Math.Max(0, defender.CreatureStats.DamageReduction - attack.Penetration);
		var damage = (int)Math.Round(baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);

		defender.TakeDamage(damage);
		onEvent(new FightEvent(FightEventKind.Hit, attacker, defender, attack.AttackType, damage));
	}

	/// <summary>
	/// The hit roll from the combat rules: 1d200, with 10 or less always missing, 190 or more
	/// always hitting, and otherwise <c>dice + bonus - 100</c> compared against armor class.
	/// </summary>
	private static bool RollsHit(Attack attack, int armorClass)
	{
		var dice = Random.Shared.Next(1, 201);

		if (dice <= 10)
			return false;
		if (dice >= 190)
			return true;

		return dice + attack.AttackBonus - 100 >= armorClass;
	}
}
