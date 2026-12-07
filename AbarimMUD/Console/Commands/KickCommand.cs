using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>kick</c> ability: <c>kick [target]</c> — a standard offensive strike.
/// </summary>
public sealed class KickCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "kick" };

	protected override string AbilityId => "kick";

	protected override Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power) =>
		OffensiveAbilityUse.Strike(context.Game, player, target, ability, power, context.WriteLine);
}
