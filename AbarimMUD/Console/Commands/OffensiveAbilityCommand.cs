using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Base for commands that use an offensive physical ability. Handles picking the target (a
/// target is required when not fighting; while fighting the current opponent is used unless
/// one is named) and the shared checks, then delegates the actual effect to
/// <see cref="UseAbility"/>. The same command is also run for a player's automatic fight skill.
/// </summary>
public abstract class OffensiveAbilityCommand : BaseCommand
{
	/// <summary>Id of the ability this command invokes.</summary>
	protected abstract string AbilityId { get; }

	public override string Description => $"use the {AbilityId} ability";

	public override string Usage => $"{Names.First()} [target]";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player || !player.IsAlive)
		{
			context.WriteLine(context.Color("Only living players can use abilities.", Ansi.Red));
			return;
		}

		if (!context.Game.TryGetAbility(AbilityId, out var ability)
			|| ability.Type != AbilityType.Physical
			|| (ability.Flags & AbilityFlags.Offensive) == 0)
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return;
		}

		if (!OffensiveAbilityUse.TryGetPower(player, ability, out var power))
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return;
		}

		if (!TryPickTarget(context, player, ability, out var target))
			return;

		UseOn(context, player, target, ability, power);
	}

	/// <summary>
	/// Picks the target from the command argument, the current fight or the room. Returns false
	/// (after explaining why) when there is no valid target.
	/// </summary>
	private bool TryPickTarget(
		CommandContext context,
		Player player,
		Ability ability,
		out Creature target)
	{
		if (player.ActiveFight is { } fight)
		{
			var opponents = fight.OpponentsOf(player);
			if (context.Argument.Length == 0)
			{
				target = opponents.FirstOrDefault(c => c.IsAlive && c.IsInWorld)!;
				if (target is null)
				{
					context.WriteLine(context.Color("You have no opponent.", Ansi.Red));
					return false;
				}

				return true;
			}

			var inFight = context.FindCreature(context.Argument);
			if (inFight is null || !inFight.IsAlive || !opponents.Contains(inFight))
			{
				context.WriteLine(context.Color("You are not fighting that.", Ansi.Red));
				target = null!;
				return false;
			}

			target = inFight;
			return true;
		}

		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color($"{ability.Name} what? Usage: {Usage}.", Ansi.Red));
			target = null!;
			return false;
		}

		var candidate = context.FindCreature(context.Argument);
		if (candidate is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			target = null!;
			return false;
		}

		if (ReferenceEquals(candidate, player))
		{
			context.WriteLine(context.Color("You cannot attack yourself.", Ansi.Red));
			target = null!;
			return false;
		}

		if (!candidate.IsAlive)
		{
			context.WriteLine(context.Color($"{candidate.Name} is dead already.", Ansi.Red));
			target = null!;
			return false;
		}

		if (candidate is Player && !context.Game.Settings.EnablePlayerKilling)
		{
			context.WriteLine(context.Color("You cannot attack other players.", Ansi.Red));
			target = null!;
			return false;
		}

		if (!OffensiveAbilityUse.CanTarget(ability, candidate))
		{
			context.WriteLine(context.Color($"{candidate.Name} cannot be targeted by {ability.Name}.", Ansi.Red));
			target = null!;
			return false;
		}

		target = candidate;
		return true;
	}

	/// <summary>Runs the standard checks, then uses the ability on <paramref name="target"/>.</summary>
	internal void UseOn(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power)
	{
		if (!OffensiveAbilityUse.CanAfford(player, ability))
		{
			context.WriteLine(context.Color(
				player.CurrentMana < ability.ManaCost
					? "You do not have enough mana."
					: "You are too tired.",
				Ansi.Red));
			return;
		}

		var fight = UseAbility(context, player, target, ability, power);
		if (fight is null)
			return;

		context.DelayNextCommands(ability.CommandLagInMs);
		if (fight.IsOver)
			context.Game.EndFight(fight);
	}

	/// <summary>
	/// Performs the ability, returning the fight it resolved in (or null when it could not be
	/// used). Each offensive command decides what its ability actually does.
	/// </summary>
	protected abstract Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power);
}
