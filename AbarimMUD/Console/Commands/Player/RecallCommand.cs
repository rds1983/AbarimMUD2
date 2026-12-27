using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Uses the <c>recall</c> spell ability: <c>recall</c>.</summary>
public sealed class RecallCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "recall" };

	public override string Usage => "recall";

	public override string Description => "return to where your journey began";

	protected override void InternalExecute(CommandContext context)
	{
		if (!context.Game.TryGetAbility("recall", out var ability)
			|| ability.Type != AbilityType.Spell
			|| ability.Special != SpecialAbility.Recall)
		{
			context.WriteLine(context.Color("You don't know how to recall.", Ansi.Red));
			return;
		}

		context.UseSpecialAbility(ability);
	}
}
