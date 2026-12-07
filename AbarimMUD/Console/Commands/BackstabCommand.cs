using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>backstab</c> ability: <c>backstab [target]</c>. Requires a stab-capable weapon
/// and makes up to the player's backstab count attempts, the first at 95% and each later one
/// 20% less likely.
/// </summary>
public sealed class BackstabCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "backstab" };

	protected override string AbilityId => "backstab";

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
			context.Game,
			player,
			target,
			ability,
			power,
			player.CreatureStats.BackstabCount,
			context.WriteLine);
	}
}
