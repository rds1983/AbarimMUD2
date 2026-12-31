using AbarimMUD.Combat;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Runs automatic player utilities once a second: auto-healing and each fighting player's
/// chosen fight skill. Each utility runs its normal command, so its rules live in one place;
/// it fires only when the player is not on command lag and can pay its costs, and using it
/// starts the command's own lag.
/// </summary>
public sealed class PlayerUtilityActivity : BaseActivity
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

		foreach (var player in game.PlayerInstances)
		{
			if (player.AutoHealSpell is not null)
			{
				UseAutoHeal(player);
				continue;
			}

			if (player.ActiveFight is { IsOver: false } fight)
				UseFightSkill(player, fight);
		}
	}

	private static void UseAutoHeal(Player player)
	{
		if (player.AutoHealSpell is not { } ability)
			return;

		if (!player.IsAlive || !player.IsInWorld)
		{
			player.InterruptAutoHeal("you can no longer continue");
			return;
		}

		// Auto-heal runs only while more than 10% below maximum hit points.
		if (!player.NeedsAutoHeal)
		{
			player.CompleteAutoHeal();
			return;
		}

		if (!player.KnownAbilities.ContainsKey(ability))
		{
			player.InterruptAutoHeal("you no longer know that spell");
			return;
		}

		if (player.CurrentMana < ability.ManaCost)
		{
			player.InterruptAutoHeal("you ran out of mana");
			return;
		}

		if (player.Session is { IsCommandLagActive: true })
			return;

		ExecuteCast(player, $"'{ability.Id}'");

		if (!player.NeedsAutoHeal)
			player.CompleteAutoHeal();
		else if (player.CurrentMana < ability.ManaCost)
			player.InterruptAutoHeal("you ran out of mana");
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

	private static void ExecuteCast(Player player, string argument)
	{
		var session = player.Session;
		Action<string> writeLine = session is null ? (_ => { }) : session.SendLine;
		var connection = session?.Connection
			?? new TextConnection(new StringReader(string.Empty), new StringWriter());

		var context = new CommandContext(player, Cast.Names.First(), argument, connection, writeLine);
		Cast.Execute(context);
	}
}
