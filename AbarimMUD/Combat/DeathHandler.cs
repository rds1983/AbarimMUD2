using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// The single place that processes a creature's death: reports it, takes the creature out of
/// its fight, removes a dead mobile from the world, reports the burial, and awards the
/// mobile's experience, gold and rolled loot to the creature that dealt the killing blow.
/// </summary>
public static class DeathHandler
{
	public static void Process(
		Creature victim,
		Creature killer,
		Action<FightEvent> onEvent)
	{
		ArgumentNullException.ThrowIfNull(victim);
		ArgumentNullException.ThrowIfNull(killer);
		ArgumentNullException.ThrowIfNull(onEvent);

		onEvent(new FightEvent(FightEventKind.Death, killer, victim, default, 0));

		if (victim is Player player)
			ReportPlayerDeath(player, killer);

		if (victim is MobileInstance mobile)
		{
			var experience = mobile.Definition.CalculateXpAward();
			var gold = mobile.Definition.Gold;
			if (killer is Player killerPlayer)
			{
				if (experience > 0)
				{
					var levelUps = killerPlayer.GainExperience(experience);
					onEvent(new FightEvent(
						FightEventKind.Experience,
						killer,
						victim,
						default,
						0,
						experience));

					foreach (var levelUp in levelUps)
					{
						onEvent(new FightEvent(
							FightEventKind.LevelUp,
							killer,
							victim,
							default,
							0,
							0,
							levelUp));
					}
				}

				if (gold > 0)
				{
					killerPlayer.GainGold(gold);
					onEvent(new FightEvent(
						FightEventKind.Gold,
						killer,
						victim,
						default,
						0,
						0,
						null,
						gold));
				}

				var looted = false;

				void RollLoot(Item item, int percentage)
				{
					if (!RandomRules.RollPercentage(percentage))
						return;

					killerPlayer.Inventory.Add(new ItemInstance(item), 1);
					looted = true;
					onEvent(new FightEvent(
						FightEventKind.Loot,
						killer,
						victim,
						default,
						0,
						LootItem: item));
				}

				foreach (var loot in mobile.Definition.Loot)
					RollLoot(loot.Item, loot.Percentage);

				foreach (var loot in GameContext.Game.GenericLoot)
				{
					if (loot.AppliesToLevel(mobile.Definition.Level))
						RollLoot(loot.Item, loot.Percentage);
				}

				if (looted)
					killerPlayer.Save();
			}

			GameContext.Game.RemoveMobile(mobile);
			onEvent(new FightEvent(FightEventKind.Bury, killer, victim, default, 0));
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
