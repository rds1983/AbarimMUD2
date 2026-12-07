using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>circlestab</c> ability: <c>circlestab [target]</c>. Requires a stab-capable
/// weapon; deals the ability's power in a volley of weapon blows.
/// </summary>
public sealed class CircleStabCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "circlestab" };

	public override string Usage => "circlestab [target]";

	public override string Description => "stab an opponent from a circling stance";

	protected override void InternalExecute(CommandContext context)
	{
		var ability = context.EnsurePhysical("circlestab");
		if (ability is null)
			return;

		if (context.Actor is not Player player)
			return;

		if (!AbilityHelper.HasStabWeapon(player))
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return;
		}

		context.UseAbility(ability, context.Argument, AbilityHelper.WeaponBlows);
	}
}

