using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>circlestab</c> ability: <c>circlestab [target]</c>. Requires a stab-capable
/// weapon and deals the ability's power in a single volley of weapon blows.
/// </summary>
public sealed class CircleStabCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "circlestab" };

	protected override string AbilityId => "circlestab";

	protected override Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power)
	{
		if (!StabBlows.HasStabWeapon(player))
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return null;
		}

		return StabVolleyUse.Use(
			context.Game, player, target, ability, power, attempts: 1, context.WriteLine);
	}
}
