using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Estimates how a fight against a creature present would go: <c>consider wolf</c>. The
/// result comes from <see cref="CombatEstimator"/>, which simulates the fight many times,
/// and is shown as both a plain-language verdict and a rough win percentage.
/// </summary>
public sealed class ConsiderCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "consider" };

	public override string Usage => "consider <target>";

	public override string Description => "estimate your chances against a creature present";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color($"Consider what? Usage: {Usage}.", Ansi.Red));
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
			context.WriteLine(context.Color("You consider yourself. You feel fine.", Ansi.Gray));
			return;
		}

		if (!target.IsAlive)
		{
			context.WriteLine(context.Color($"{target.Name} is dead already.", Ansi.Red));
			return;
		}

		var estimate = CombatEstimator.Estimate(context.Actor, target);
		context.WriteLine(context.Color($"You size up {target.Name}.", Ansi.Gray));
		context.WriteLine(Render(context, estimate));
	}

	/// <summary>Turns an estimate into a coloured verdict line.</summary>
	private static string Render(CommandContext context, CombatEstimate estimate)
	{
		if (!estimate.AttackerCanDamage && !estimate.DefenderCanDamage)
			return context.Color("Neither of you can hurt the other; the fight would never end.", Ansi.Gray);

		if (!estimate.AttackerCanDamage)
			return context.Color("You cannot harm it. You would surely lose.", Ansi.BoldRed);

		if (!estimate.DefenderCanDamage)
			return context.Color("It cannot harm you. You would surely win.", Ansi.BoldGreen);

		var (text, color) = Verdict(estimate.WinChance, estimate.AttackerHitpointsFraction);
		return context.Color($"{text}.", color);
	}

	/// <summary>
	/// Words how the fight would go from the win chance and how much health the attacker would
	/// have left. A high win chance is not "easy" if it costs most of your hit points, so the
	/// margin overrides the verdict in that case.
	/// </summary>
	public static (string Text, string Color) Verdict(double winChance, double healthRemaining) =>
		winChance switch
		{
			>= 0.90 when healthRemaining >= 0.60 => ("You would win easily", Ansi.BoldGreen),
			>= 0.90 when healthRemaining >= 0.25 => ("You would win, but it would be a hard fight", Ansi.Yellow),
			>= 0.90 => ("You would win, but only just", Ansi.Yellow),
			>= 0.75 => ("You would probably win", Ansi.Green),
			>= 0.60 => ("You would have the upper hand", Ansi.Green),
			>= 0.40 => ("It is too close to call", Ansi.Yellow),
			>= 0.25 => ("You would likely lose", Ansi.BoldYellow),
			>= 0.10 => ("You would be in grave danger", Ansi.Red),
			_ => ("You would be slaughtered", Ansi.BoldRed),
		};
}
