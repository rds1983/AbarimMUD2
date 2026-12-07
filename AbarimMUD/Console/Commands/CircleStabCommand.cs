using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Uses the <c>circlestab</c> ability: <c>circlestab [target]</c>.</summary>
public sealed class CircleStabCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "circlestab" };

	protected override string AbilityId => "circlestab";

	protected override bool ValidateUse(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power)
	{
		if (!StabBlows.HasStabWeapon(player))
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return false;
		}

		return true;
	}
}
