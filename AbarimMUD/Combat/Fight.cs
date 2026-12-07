using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// A fight between two groups of creatures. A round runs in three phases: the attacker side's
/// opening attacks, then all of the defender side's attacks, then the attacker side's
/// remaining attacks. The fight is over as soon as a side has no living member in the world.
/// A creature joins an existing fight by attacking one of its members: it takes the side
/// opposing the creature it attacked. Combat is reported as a stream of
/// <see cref="FightEvent"/>s which each recipient renders for itself.
/// </summary>
public sealed class Fight
{
	private readonly List<Creature> _attackerSide = new();
	private readonly List<Creature> _defenderSide = new();
	private readonly Dictionary<Creature, Creature> _killers = new();
	private readonly HashSet<Creature> _reportedDeaths = new();

	public Fight(Creature attacker, Creature target)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(target);

		_attackerSide.Add(attacker);
		_defenderSide.Add(target);
	}

	/// <summary>The side that started the fight.</summary>
	public IReadOnlyList<Creature> AttackerSide => _attackerSide;

	/// <summary>The side that was first attacked.</summary>
	public IReadOnlyList<Creature> DefenderSide => _defenderSide;

	/// <summary>Every creature in the fight, on either side.</summary>
	public IEnumerable<Creature> Members => _attackerSide.Concat(_defenderSide);

	/// <summary>When the last round ran (or when the fight started).</summary>
	public DateTime LastRound { get; set; }

	/// <summary>True once one side has no living member left in the world.</summary>
	public bool IsOver => !HasFighters(_attackerSide) || !HasFighters(_defenderSide);

	/// <summary>True when <paramref name="creature"/> is on either side of this fight.</summary>
	public bool Contains(Creature creature) =>
		_attackerSide.Contains(creature) || _defenderSide.Contains(creature);

	/// <summary>The side opposing <paramref name="creature"/>, or empty when it is not fighting.</summary>
	public IReadOnlyList<Creature> OpponentsOf(Creature creature)
	{
		if (_attackerSide.Contains(creature))
			return _defenderSide;
		if (_defenderSide.Contains(creature))
			return _attackerSide;

		return Array.Empty<Creature>();
	}

	/// <summary>
	/// Adds <paramref name="creature"/> to the side opposing <paramref name="knownFoe"/>, so
	/// attacking a fighter makes you their enemy. Returns false when the creature is already
	/// in the fight.
	/// </summary>
	public bool JoinOpposing(Creature creature, Creature knownFoe)
	{
		ArgumentNullException.ThrowIfNull(creature);
		ArgumentNullException.ThrowIfNull(knownFoe);

		if (Contains(creature))
			return false;

		var side = _attackerSide.Contains(knownFoe)
			? _defenderSide
			: _defenderSide.Contains(knownFoe)
				? _attackerSide
				: throw new InvalidOperationException("The known foe is not in this fight.");

		side.Add(creature);
		return true;
	}

	/// <summary>Takes <paramref name="creature"/> out of the fight. Returns false when absent.</summary>
	public bool Remove(Creature creature) =>
		_attackerSide.Remove(creature) | _defenderSide.Remove(creature);

	/// <summary>
	/// Resolves the initiating strike: <paramref name="attacker"/> makes a single attack (its
	/// first) against <paramref name="target"/>, whether it started the fight or joined one.
	/// </summary>
	public void RunOpeningRound(Creature attacker, Creature target, Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(onEvent);

		var attack = attacker.CreatureStats.Attacks.FirstOrDefault();
		if (attack is not null && attacker.IsAlive && target.IsAlive)
			ResolveAttack(attacker, target, attack, onEvent);

		ReportDeaths(onEvent);
	}

	/// <summary>
	/// Resolves an ability strike: the usual hit roll using the attacker's first attack, then
	/// damage between <paramref name="minimumDamage"/> and <paramref name="maximumDamage"/>
	/// (cut by the target's damage reduction). Any deaths are reported. Returns after one
	/// strike, whether it hit or missed.
	/// </summary>
	public void RunAbilityStrike(
		Creature attacker,
		Creature target,
		int minimumDamage,
		int maximumDamage,
		AttackType attackType,
		Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(onEvent);

		if (minimumDamage < 0)
			throw new ArgumentOutOfRangeException(nameof(minimumDamage));
		if (maximumDamage < minimumDamage)
			throw new ArgumentOutOfRangeException(nameof(maximumDamage));

		var attack = attacker.CreatureStats.Attacks.FirstOrDefault();
		if (attack is not null && attacker.IsAlive && target.IsAlive)
			ResolveAbilityDamage(attacker, target, attack, minimumDamage, maximumDamage, attackType, onEvent);

		ReportDeaths(onEvent);
	}

	/// <summary>
	/// Runs one round in three phases: the attacker side's opening attacks (one each), then
	/// all of the defender side's attacks, then the attacker side's remaining attacks.
	/// </summary>
	public void RunRound(Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(onEvent);

		ActFirst(_attackerSide, _defenderSide, onEvent);
		if (!HasFighters(_defenderSide))
		{
			ReportDeaths(onEvent);
			return;
		}

		ActAll(_defenderSide, _attackerSide, onEvent);
		if (!HasFighters(_attackerSide))
		{
			ReportDeaths(onEvent);
			return;
		}

		ActRest(_attackerSide, _defenderSide, onEvent);
		ReportDeaths(onEvent);
	}

	/// <summary>Each living member of <paramref name="acting"/> makes its first attack.</summary>
	private void ActFirst(
		List<Creature> acting,
		List<Creature> opposing,
		Action<FightEvent> onEvent)
	{
		foreach (var creature in acting.ToList())
		{
			if (!creature.IsAlive || !creature.IsInWorld)
				continue;

			var attack = creature.CreatureStats.Attacks.FirstOrDefault();
			if (attack is null)
				continue;

			var target = FirstFighter(opposing);
			if (target is null)
				return;

			ResolveAttack(creature, target, attack, onEvent);
		}
	}

	/// <summary>Each living member of <paramref name="acting"/> makes all of its attacks.</summary>
	private void ActAll(
		List<Creature> acting,
		List<Creature> opposing,
		Action<FightEvent> onEvent)
	{
		foreach (var creature in acting.ToList())
		{
			if (!creature.IsAlive || !creature.IsInWorld)
				continue;

			foreach (var attack in creature.CreatureStats.Attacks)
			{
				for (var i = 0; i < attack.Count; i++)
				{
					var target = FirstFighter(opposing);
					if (target is null)
						return;

					ResolveAttack(creature, target, attack, onEvent);
				}
			}
		}
	}

	/// <summary>
	/// Each living member of <paramref name="acting"/> makes every attack after its first.
	/// </summary>
	private void ActRest(
		List<Creature> acting,
		List<Creature> opposing,
		Action<FightEvent> onEvent)
	{
		foreach (var creature in acting.ToList())
		{
			if (!creature.IsAlive || !creature.IsInWorld)
				continue;

			var first = true;
			foreach (var attack in creature.CreatureStats.Attacks)
			{
				for (var i = 0; i < attack.Count; i++)
				{
					if (first)
					{
						first = false;
						continue;
					}

					var target = FirstFighter(opposing);
					if (target is null)
						return;

					ResolveAttack(creature, target, attack, onEvent);
				}
			}
		}
	}

	private void ResolveAttack(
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

		if (!defender.IsAlive)
			_killers[defender] = attacker;
	}

	private void ResolveAbilityDamage(
		Creature attacker,
		Creature defender,
		Attack hitSource,
		int minimumDamage,
		int maximumDamage,
		AttackType attackType,
		Action<FightEvent> onEvent)
	{
		if (!attacker.IsAlive || !defender.IsAlive)
			return;

		if (!RollsHit(hitSource, defender.CreatureStats.ArmorClass))
		{
			onEvent(new FightEvent(FightEventKind.Miss, attacker, defender, attackType, 0));
			return;
		}

		var baseDamage = Random.Shared.Next(minimumDamage, maximumDamage + 1);
		var reduction = Math.Max(0, defender.CreatureStats.DamageReduction);
		var damage = (int)Math.Round(baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);

		defender.TakeDamage(damage);
		onEvent(new FightEvent(FightEventKind.Hit, attacker, defender, attackType, damage));

		if (!defender.IsAlive)
			_killers[defender] = attacker;
	}

	/// <summary>
	/// Reports every creature that has died since the last report: emits its death, and for a
	/// mobile removes it from the world and emits the burial. The dead creature leaves the
	/// fight, so it is free to move and regenerate again.
	/// </summary>
	private void ReportDeaths(Action<FightEvent> onEvent)
	{
		foreach (var creature in Members.ToList())
		{
			if (creature.IsAlive || !_reportedDeaths.Add(creature))
				continue;

			var killer = _killers.GetValueOrDefault(creature)
				?? Members.FirstOrDefault(m => !ReferenceEquals(m, creature) && m.IsAlive)
				?? creature;

			onEvent(new FightEvent(FightEventKind.Death, killer, creature, default, 0));

			if (creature is MobileInstance mobile)
			{
				GameContext.Game.RemoveMobile(mobile);
				onEvent(new FightEvent(FightEventKind.Bury, killer, creature, default, 0));
			}

			Remove(creature);
			creature.ActiveFight = null;
		}
	}

	private static Creature? FirstFighter(List<Creature> side) =>
		side.FirstOrDefault(c => c.IsAlive && c.IsInWorld);

	private static bool HasFighters(List<Creature> side) =>
		side.Any(c => c.IsAlive && c.IsInWorld);

	/// <summary>
	/// The hit roll from the combat rules: 1d200, with 10 or less always missing, 190 or more
	/// always hitting, and otherwise <c>dice + bonus - 100</c> compared against armor class.
	/// </summary>
	public static bool RollsHit(Attack attack, int armorClass)
	{
		var dice = Random.Shared.Next(1, 201);

		if (dice <= 10)
			return false;
		if (dice >= 190)
			return true;

		return dice + attack.AttackBonus - 100 >= armorClass;
	}
}
