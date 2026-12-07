using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Base for commands that use an offensive physical ability. With no fight in progress, a
/// target is required and starts the fight; while fighting, the target may be omitted and the
/// actor's current opponent is used. The strike uses the normal hit roll from the attacker's
/// first attack, then deals damage between the ability's power and power + 4, cut by the
/// target's damage reduction.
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
			context.WriteLine(context.Color("You do not know that ability.", Ansi.Red));
			return;
		}

		var fight = player.ActiveFight;
		Creature target;

		if (fight is not null)
		{
			var opponents = fight.OpponentsOf(player);
			if (context.Argument.Length > 0)
			{
				var candidate = context.FindCreature(context.Argument);
				if (candidate is null || !candidate.IsAlive || !opponents.Contains(candidate))
				{
					context.WriteLine(context.Color("You are not fighting that.", Ansi.Red));
					return;
				}

				target = candidate;
			}
			else
			{
				var opponent = opponents.FirstOrDefault(c => c.IsAlive && c.IsInWorld);
				if (opponent is null)
				{
					context.WriteLine(context.Color("You have no opponent.", Ansi.Red));
					return;
				}

				target = opponent;
			}
		}
		else
		{
			if (context.Argument.Length == 0)
			{
				context.WriteLine(context.Color($"{ability.Name} what? Usage: {Usage}.", Ansi.Red));
				return;
			}

			var candidate = context.FindCreature(context.Argument);
			if (candidate is null)
			{
				context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
				return;
			}

			if (ReferenceEquals(candidate, player))
			{
				context.WriteLine(context.Color("You cannot attack yourself.", Ansi.Red));
				return;
			}

			if (!candidate.IsAlive)
			{
				context.WriteLine(context.Color($"{candidate.Name} is dead already.", Ansi.Red));
				return;
			}

			if (candidate is Player && !context.Game.Settings.EnablePlayerKilling)
			{
				context.WriteLine(context.Color("You cannot attack other players.", Ansi.Red));
				return;
			}

			target = candidate;
		}

		if ((ability.Flags & AbilityFlags.TargetFullHp) != 0
			&& target.CurrentHitpoints < target.MaxHitpoints)
		{
			context.WriteLine(context.Color($"{target.Name} is not at full health.", Ansi.Red));
			return;
		}

		if ((ability.Flags & AbilityFlags.NotFighting) != 0 && target.IsFighting)
		{
			context.WriteLine(context.Color($"{target.Name} is already fighting.", Ansi.Red));
			return;
		}

		if (!ValidateUse(context, player, target, ability, power))
			return;

		if (player.CurrentMana < ability.ManaCost)
		{
			context.WriteLine(context.Color("You do not have enough mana.", Ansi.Red));
			return;
		}

		if (player.CurrentMoves < ability.MvCost)
		{
			context.WriteLine(context.Color("You are too tired.", Ansi.Red));
			return;
		}

		var usedFight = UseAbility(context, player, target, ability, power);
		if (usedFight is null)
			return;

		context.DelayNextCommands(ability.CommandLagInMs);
		if (usedFight.IsOver)
			context.Game.EndFight(usedFight);
	}

	/// <summary>Lets a derived command reject the use before costs are checked.</summary>
	protected virtual bool ValidateUse(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power) => true;

	/// <summary>Performs the ability. Derived commands can replace the default strike.</summary>
	protected virtual Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power) =>
		OffensiveAbilityUse.Use(context.Game, player, target, ability, context.WriteLine);
}
