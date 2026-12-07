using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Uses a stab ability that makes a single normal hit roll and, on a hit, deals the ability's
/// power in weapon blows. Requires a stab-capable weapon.
/// </summary>
public static class StabStrikeUse
{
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

		if (!StabBlows.HasStabWeapon(player))
			return null;

		if (power <= 0 || !OffensiveAbilityUse.CanAfford(player, ability))
			return null;

		player.TrySpendMana(ability.ManaCost);
		player.TrySpendMoves(ability.MvCost);

		if (ability.CommandLagInMs > 0)
			player.Session?.DelayCommands(TimeSpan.FromMilliseconds(ability.CommandLagInMs));

		var fight = player.ActiveFight ?? game.StartFight(player, target);
		var attack = player.CreatureStats.Attacks.FirstOrDefault();

		if (attack is null || !Fight.RollsHit(attack, target.CreatureStats.ArmorClass))
		{
			OffensiveAbilityUse.SendMessages(
				game, player, target, ability, AbilityOutcome.Miss, 0, writeUser);
			return fight;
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

		return fight;
	}
}
