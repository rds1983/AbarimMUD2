using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Combat;

/// <summary>
/// Uses each fighting player's chosen fight skill once per round. The skill runs through the
/// same <see cref="OffensiveAbilityCommand"/> as typing the command would, so its rules live in
/// one place, provided the player knows it, can pay its costs and is not on command lag.
/// </summary>
public static class FightSkillUser
{
	private static readonly Dictionary<string, OffensiveAbilityCommand> Commands =
		new(StringComparer.OrdinalIgnoreCase)
		{
			["kick"] = new KickCommand(),
			["backstab"] = new BackstabCommand(),
			["circlestab"] = new CircleStabCommand(),
			["deathtouch"] = new DeathtouchCommand(),
		};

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

	/// <summary>Uses <paramref name="player"/>'s fight skill once, if it is available.</summary>
	public static bool TryUseFor(Game game, Fight fight, Player player)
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

		if (!Commands.TryGetValue(ability.Id, out var command))
			return false;

		if (!OffensiveAbilityUse.TryGetPower(player, ability, out var power)
			|| !OffensiveAbilityUse.CanAfford(player, ability))
			return false;

		var target = fight.OpponentsOf(player)
			.FirstOrDefault(creature => creature.IsAlive
				&& creature.IsInWorld
				&& OffensiveAbilityUse.CanTarget(ability, creature));
		if (target is null)
			return false;

		var session = player.Session;
		Action<string> writeLine = session is null ? (_ => { }) : session.SendLine;
		var connection = session?.Connection
			?? new TextConnection(new StringReader(string.Empty), new StringWriter());

		var context = new CommandContext(
			player, command.Names.First(), target.Name, connection, writeLine);
		command.UseOn(context, player, target, ability, power);

		// No game-loop dispatch runs for a fight skill, so start the command lag here.
		if (session is not null && context.CommandLag > TimeSpan.Zero)
			session.DelayCommands(context.CommandLag);

		return true;
	}
}
