using AbarimMUD.Activities;
using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Starts a fight with a creature present: <c>kill wolf</c>. The attacker makes one attack
/// immediately and the fight is then run round by round by
/// <see cref="Activities.FightActivity"/>.
/// </summary>
public sealed class KillCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "kill" };

	public override string Usage => "kill <target>";

	public override string Description => "attack a creature present";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color($"Kill what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (context.Actor.IsFighting)
		{
			context.WriteLine(context.Color("You are already fighting!", Ansi.Red));
			return;
		}

		var target = context.FindCreature(context.Argument);
		if (target is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			return;
		}

		if (ReferenceEquals(target, context.Actor))
		{
			context.WriteLine(context.Color("You cannot attack yourself.", Ansi.Red));
			return;
		}

		if (!target.IsAlive)
		{
			context.WriteLine(context.Color($"{target.Name} is dead already.", Ansi.Red));
			return;
		}

		if (context.Actor is Player && target is Player && !context.Game.Settings.EnablePlayerKilling)
		{
			context.WriteLine(context.Color("You cannot attack other players.", Ansi.Red));
			return;
		}

		// Starting a fight is its own first strike, then the fight continues by itself. If the
		// target is already fighting, this joins their fight on the opposing side.
		var fight = context.Game.StartFight(context.Actor, target);

		var events = new List<FightEvent>();
		fight.RunOpeningRound(context.Actor, target, events.Add);

		// BaseCommand.Execute prompts the player who ran the command after it returns, so don't
		// prompt them again here; everyone else in the room is prompted by this delivery.
		var actorSession = (context.Actor as Player)?.Session;
		FightNotifier.Deliver(fight, events, actorSession);

		if (fight.IsOver)
			context.Game.EndFight(fight);
	}
}
