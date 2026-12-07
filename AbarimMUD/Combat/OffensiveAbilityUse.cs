using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// The shared implementation of using an offensive ability: checks the player knows it and
/// can pay its costs, spends them, resolves the strike, starts the ability's command lag, and
/// sends the ability's messages to the user and the room. Used by both the ability command
/// and automatic fight skills.
/// </summary>
public static class OffensiveAbilityUse
{
	public static bool TryGetPower(Player player, Ability ability, out int power)
	{
		power = 0;

		if (ability.Type != AbilityType.Physical || (ability.Flags & AbilityFlags.Offensive) == 0)
			return false;

		return player.KnownAbilities.TryGetValue(ability, out power);
	}

	public static bool CanAfford(Player player, Ability ability) =>
		player.CurrentMana >= ability.ManaCost && player.CurrentMoves >= ability.MvCost;

	/// <summary>Whether <paramref name="target"/> satisfies the ability's targeting flags.</summary>
	public static bool CanTarget(Ability ability, Creature target)
	{
		if ((ability.Flags & AbilityFlags.TargetFullHp) != 0
			&& target.CurrentHitpoints < target.MaxHitpoints)
			return false;

		if ((ability.Flags & AbilityFlags.NotFighting) != 0 && target.IsFighting)
			return false;

		return true;
	}

	/// <summary>
	/// Uses <paramref name="ability"/> on <paramref name="target"/>, starting or joining a
	/// fight when needed. Returns the fight, or <c>null</c> when the ability could not be used.
	/// When <paramref name="writeUser"/> is given, the user's lines go there (no prompt); when
	/// it is null they go to the player's session.
	/// </summary>
	public static Fight? Use(
		Game game,
		Player player,
		Creature target,
		Ability ability,
		Action<string>? writeUser)
	{
		ArgumentNullException.ThrowIfNull(game);
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(ability);

		if (!TryGetPower(player, ability, out var power)
			|| !CanAfford(player, ability)
			|| !CanTarget(ability, target))
			return null;

		var fight = player.ActiveFight ?? game.StartFight(player, target);

		player.TrySpendMana(ability.ManaCost);
		player.TrySpendMoves(ability.MvCost);

		var attackType = Enum.TryParse<AttackType>(ability.Id, ignoreCase: true, out var parsed)
			? parsed
			: AttackType.Hit;

		var events = new List<FightEvent>();
		fight.RunAbilityStrike(player, target, power, power + 4, attackType, events.Add);

		if (ability.CommandLagInMs > 0)
			player.Session?.DelayCommands(TimeSpan.FromMilliseconds(ability.CommandLagInMs));

		SendMessages(game, player, target, ability, events, writeUser);
		return fight;
	}

	private static void SendMessages(
		Game game,
		Player player,
		Creature target,
		Ability ability,
		List<FightEvent> events,
		Action<string>? writeUser)
	{
		if (events.Count == 0)
			return;

		var killed = events.Any(e =>
			e.Kind == FightEventKind.Death && ReferenceEquals(e.Defender, target));
		var missed = events.Any(e => e.Kind == FightEventKind.Miss);
		var damage = events.FirstOrDefault(e => e.Kind == FightEventKind.Hit).Damage;

		var (userMessage, roomMessage) = killed
			? (ability.KillToUser, ability.KillToRoom)
			: missed
				? (ability.MissToUser, ability.MissToRoom)
				: (ability.HitToUser, ability.HitToRoom);

		var burials = events.Where(e => e.Kind == FightEventKind.Bury).ToList();
		var supportsColor = player.Session?.Connection.SupportsColor ?? false;

		var userLines = new List<string>();
		var userText = Console.RichText.Render(
			AbilityMessageTemplate.Render(userMessage, player, target, damage),
			supportsColor);
		if (userText.Length > 0)
			userLines.Add(userText);
		userLines.AddRange(burials.Select(burial =>
			FightRenderer.Render(burial, player, supportsColor)));

		if (writeUser is not null)
		{
			foreach (var line in userLines)
				writeUser(line);
		}
		else if (player.Session is { } userSession && userLines.Count > 0)
		{
			userSession.SendExternalBatch(userLines);
		}

		if (player.CurrentRoom is not { } room)
			return;

		foreach (var creature in game.GetRoomCreatures(room))
		{
			if (ReferenceEquals(creature, player))
				continue;
			if (creature is not Player viewer || viewer.Session is not { } session)
				continue;

			var lines = new List<string>();
			var roomText = Console.RichText.Render(
				AbilityMessageTemplate.Render(roomMessage, player, target, damage),
				session.Connection.SupportsColor);
			if (roomText.Length > 0)
				lines.Add(roomText);
			lines.AddRange(burials.Select(burial =>
				FightRenderer.Render(burial, viewer, session.Connection.SupportsColor)));

			if (lines.Count > 0)
				session.SendExternalBatch(lines);
		}
	}
}
