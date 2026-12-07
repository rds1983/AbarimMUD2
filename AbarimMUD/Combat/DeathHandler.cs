using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// The single place that processes a creature's death: reports it, takes the creature out of
/// its fight, removes a dead mobile from the world, and reports the burial. Rewards such as
/// experience and loot belong here too.
/// </summary>
public static class DeathHandler
{
	public static void Process(Creature victim, Creature killer, Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(victim);
		ArgumentNullException.ThrowIfNull(killer);
		ArgumentNullException.ThrowIfNull(onEvent);

		onEvent(new FightEvent(FightEventKind.Death, killer, victim, default, 0));

		if (victim is Player player)
			ReportPlayerDeath(player, killer);

		if (victim is MobileInstance mobile)
		{
			GameContext.Game.RemoveMobile(mobile);
			onEvent(new FightEvent(FightEventKind.Bury, killer, victim, default, 0));

			// Future: grant experience, drop loot and leave a corpse here.
		}

		victim.ActiveFight?.Remove(victim);
		victim.ActiveFight = null;
	}

	/// <summary>Reports a player's death to every builder, admin and owner in the game.</summary>
	private static void ReportPlayerDeath(Player player, Creature killer)
	{
		var location = player.CurrentRoom?.Name ?? "an unknown place";
		var slayer = ReferenceEquals(killer, player) ? "unknown causes" : killer.Name;
		var message =
			$"{player.Name} (level {player.Level} {player.Class.Name}) was slain by {slayer} in {location}.";

		GameContext.Game.NotifyStaff(message, player);
	}
}
