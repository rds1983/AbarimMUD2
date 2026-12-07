using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>deathtouch</c> ability: <c>deathtouch [target]</c>. Like backstab but made
/// bare-handed, and always a single attempt.
/// </summary>
public sealed class DeathtouchCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "deathtouch" };

	protected override string AbilityId => "deathtouch";

	protected override Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power)
	{
		if (player.Equipment.Weapon is not null)
		{
			context.WriteLine(context.Color("Deathtouch requires empty hands.", Ansi.Red));
			return null;
		}

		return StabVolleyUse.Use(
			context.Game,
			player,
			target,
			ability,
			power,
			attempts: 1,
			context.WriteLine,
			canUse: p => p.Equipment.Weapon is null);
	}
}
