using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Uses the backstab ability: with a stab weapon, makes up to the player's backstab count
/// attempts at decreasing chances (95%, 75%, ...). Each successful attempt makes a normal hit
/// roll; on a hit it deals the ability's power in weapon blows.
/// </summary>
public static class BackstabUse
{
	private const int InitialChance = 95;
	private const int ChanceStep = 20;

	public static Fight? Use(
		Game game,
		Player player,
		Creature target,
		Ability ability,
		int power,
		Action<string>? writeUser)
	{
		ArgumentNullException.ThrowIfNull(game);
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(ability);

		if (player.Equipment.Weapon?.Definition is not { } weapon
			|| (weapon.Flags & ItemFlags.Stab) == 0)
			return null;

		var attempts = player.CreatureStats.BackstabCount;
		if (attempts <= 0 || power <= 0 || !OffensiveAbilityUse.CanAfford(player, ability))
			return null;

		player.TrySpendMana(ability.ManaCost);
		player.TrySpendMoves(ability.MvCost);

		var fight = player.ActiveFight ?? game.StartFight(player, target);
		var attack = player.CreatureStats.Attacks.FirstOrDefault();
		var chance = InitialChance;

		for (var attempt = 0; attempt < attempts && player.IsAlive && target.IsAlive; attempt++)
		{
			if (Random.Shared.Next(100) >= chance)
			{
				OffensiveAbilityUse.SendMessages(
					game, player, target, ability, AbilityOutcome.Miss, 0, writeUser);
				break;
			}

			chance -= ChanceStep;

			if (attack is null || !Fight.RollsHit(attack, target.CreatureStats.ArmorClass))
			{
				OffensiveAbilityUse.SendMessages(
					game, player, target, ability, AbilityOutcome.Miss, 0, writeUser);
				continue;
			}

			var damage = 0;
			for (var blow = 0; blow < power; blow++)
			{
				var baseDamage = Random.Shared.Next(attack.MinimumDamage, attack.MaximumDamage + 1);
				var reduction = Math.Max(0, target.CreatureStats.DamageReduction - attack.Penetration);
				damage += (int)Math.Round(
					baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);
			}

			target.TakeDamage(damage);
			var killed = !target.IsAlive;

			var burials = new List<FightEvent>();
			if (killed)
			{
				var deathEvents = new List<FightEvent>();
				DeathHandler.Process(target, player, deathEvents.Add);
				burials.AddRange(deathEvents.Where(e => e.Kind == FightEventKind.Bury));
			}

			OffensiveAbilityUse.SendMessages(
				game,
				player,
				target,
				ability,
				killed ? AbilityOutcome.Kill : AbilityOutcome.Hit,
				damage,
				writeUser,
				burials);

			if (killed)
				break;
		}

		return fight;
	}
}
