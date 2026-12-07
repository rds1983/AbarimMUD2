using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Uses the <c>kick</c> ability: <c>kick [target]</c>.</summary>
public sealed class KickCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "kick" };

	public override string Usage => "kick [target]";

	public override string Description => "kick an opponent";

	public override void Execute(CommandContext context)
	{
		var ability = context.EnsurePhysical("kick");
		if (ability is not null)
			context.UseAbility(ability, context.Argument, AbilityHelper.Strike);
	}
}
