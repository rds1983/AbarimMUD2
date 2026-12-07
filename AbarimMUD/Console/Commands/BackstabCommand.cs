using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Uses the <c>backstab</c> ability: <c>backstab [target]</c>.</summary>
public sealed class BackstabCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "backstab" };

	protected override string AbilityId => "backstab";

	protected override bool ValidateUse(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power)
	{
		if (player.Equipment.Weapon?.Definition is not { } weapon
			|| (weapon.Flags & ItemFlags.Stab) == 0)
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return false;
		}

		if (player.CreatureStats.BackstabCount <= 0)
		{
			context.WriteLine(context.Color("You do not know how to backstab.", Ansi.Red));
			return false;
		}

		return true;
	}

	protected override Fight? UseAbility(
		CommandContext context,
		Player player,
		Creature target,
		Ability ability,
		int power) =>
		BackstabUse.Use(context.Game, player, target, ability, power, context.WriteLine);
}
