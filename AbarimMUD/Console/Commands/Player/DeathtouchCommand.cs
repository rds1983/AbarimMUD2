using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>deathtouch</c> ability: <c>deathtouch [target]</c>. Like backstab but made
/// bare-handed, and always a single attempt.
/// </summary>
public sealed class DeathtouchCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "deathtouch" };

	public override string Usage => "deathtouch [target]";

	public override string Description => "strike a foe's life thread bare-handed";

	protected override void InternalExecute(CommandContext context)
	{
		var ability = context.EnsurePhysical("deathtouch");
		if (ability is null)
			return;

		if (context.Actor is Player { Equipment.Weapon: not null })
		{
			context.WriteLine(context.Color("Deathtouch requires empty hands.", Ansi.Red));
			return;
		}

		context.UseAbility(ability, context.Argument, AbilityHelper.WeaponBlows);
	}
}
