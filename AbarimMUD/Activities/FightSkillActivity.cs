using AbarimMUD.Combat;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Uses each fighting player's chosen fight skill once a second. The skill runs its normal
/// command, so its rules live in one place; it fires only when the player is not on command lag
/// and can pay its costs, and using it starts the command's own lag.
/// </summary>
public sealed class FightSkillActivity : BaseActivity
{
	// Only abilities with the fightSkill flag belong here.
	private static readonly Dictionary<string, BaseCommand> Commands =
		new(StringComparer.OrdinalIgnoreCase)
		{
			["kick"] = new KickCommand(),
			["circlestab"] = new CircleStabCommand(),
			["strike"] = new StrikeCommand(),
		};

	private static readonly CastCommand Cast = new();

	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;

		foreach (var fight in game.Fights.ToList())
		{
			if (fight.IsOver)
				continue;

			foreach (var player in fight.Members.OfType<Player>().ToList())
			{
				UseFightSkill(player, fight);

				if (fight.IsOver)
					break;
			}
		}
	}

	private static void UseFightSkill(Player player, Fight fight)
	{
		if (!player.IsAlive || !player.IsInWorld)
			return;

		if (player.FightSkill is not { } ability
			|| (ability.Flags & AbilityFlags.FightSkill) == 0)
			return;

		if (player.Session is { IsCommandLagActive: true })
			return;

		BaseCommand command;
		string argument;
		if (ability.Type == AbilityType.Physical)
		{
			if (!Commands.TryGetValue(ability.Id, out command!))
				return;
			argument = string.Empty;
		}
		else if (ability.Type == AbilityType.Spell)
		{
			command = Cast;
			argument = $"'{ability.Id}'";
		}
		else
		{
			return;
		}

		if (!player.KnownAbilities.ContainsKey(ability)
			|| player.CurrentMana < ability.ManaCost
			|| player.CurrentMoves < ability.MvCost)
			return;

		if (!fight.OpponentsOf(player).Any(creature => creature.IsAlive && creature.IsInWorld))
			return;

		var session = player.Session;
		Action<string> writeLine = session is null ? (_ => { }) : session.SendLine;
		var connection = session?.Connection
			?? new TextConnection(new StringReader(string.Empty), new StringWriter());

		var context = new CommandContext(player, command.Names.First(), argument, connection, writeLine);
		command.Execute(context);
	}
}
