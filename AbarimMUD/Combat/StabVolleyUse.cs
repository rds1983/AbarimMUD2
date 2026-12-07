using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Uses a stab ability that makes a series of attempts: makes up to <paramref name="attempts"/>
/// attempts at decreasing chances (95%, 75%, ...). Each attempt makes a normal hit roll; on a
/// hit it deals the ability's power in blows of the player's current (weapon or unarmed)
/// attack. <paramref name="canUse"/> decides whether the player may use the ability at all.
/// </summary>
public static class StabVolleyUse
{
	private const int InitialChance = 95;
	private const int ChanceStep = 20;

	public static Fight? Use(
		Game game,
		Player player,
		Creature target,
		Ability ability,
		int power,
		int attempts,
		Action<string>? writeUser,
		Func<Player, bool>? canUse = null)
	{
		ArgumentNullException.ThrowIfNull(game);
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(ability);

		canUse ??= StabBlows.HasStabWeapon;
		if (!canUse(player))
			return null;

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

			var damage = StabBlows.Calculate(attack, target, power);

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
