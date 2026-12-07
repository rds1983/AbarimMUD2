using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Uses each fighting player's chosen fight skill once per round, provided it is an offensive
/// fight-skill ability, the player knows it and can pay its costs, and their session is not
/// currently holding commands behind a lag.
/// </summary>
public static class FightSkillUser
{
	public static void Use(Game game, Fight fight)
	{
		ArgumentNullException.ThrowIfNull(game);
		ArgumentNullException.ThrowIfNull(fight);

		foreach (var player in fight.Members.OfType<Player>().ToList())
		{
			TryUseFor(game, fight, player);

			if (fight.IsOver)
				return;
		}
	}

	/// <summary>
	/// Uses <paramref name="player"/>'s fight skill once, if it is available. Returns true when
	/// the ability was used. <paramref name="writeUser"/> is forwarded to the ability messages.
	/// </summary>
	public static bool TryUseFor(
		Game game,
		Fight fight,
		Player player,
		Action<string>? writeUser = null)
	{
		ArgumentNullException.ThrowIfNull(game);
		ArgumentNullException.ThrowIfNull(fight);
		ArgumentNullException.ThrowIfNull(player);

		if (!player.IsAlive || !player.IsInWorld)
			return false;

		if (player.FightSkill is not { } ability)
			return false;

		if ((ability.Flags & AbilityFlags.FightSkill) == 0)
			return false;

		if (player.Session is { IsCommandLagActive: true })
			return false;

		var target = fight.OpponentsOf(player)
			.FirstOrDefault(creature => creature.IsAlive
				&& creature.IsInWorld
				&& OffensiveAbilityUse.CanTarget(ability, creature));
		if (target is null)
			return false;

		return OffensiveAbilityUse.Use(game, player, target, ability, writeUser) is not null;
	}
}
