using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>strike</c> ability: <c>strike [target]</c>. The monk's answer to circlestab:
/// made bare-handed, it lands a single precise strike for the ability's power.
/// </summary>
public sealed class StrikeCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "strike" };

	public override string Usage => "strike [target]";

	public override string Description => "deliver a single precise strike to an opponent";

	protected override void InternalExecute(CommandContext context)
	{
		var ability = context.EnsurePhysical("strike");
		if (ability is null)
			return;

		if (context.Actor is Player { Equipment.Weapon: not null })
		{
			context.WriteLine(context.Color("Strike requires empty hands.", Ansi.Red));
			return;
		}

		context.UseAbility(ability, context.Argument, AbilityHelper.WeaponBlows);
	}
}
