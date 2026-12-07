using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>backstab</c> ability: <c>backstab [target]</c>. Requires a stab-capable weapon
/// and makes up to the player's backstab count attempts, the first at 95% and each later one
/// 20% less likely.
/// </summary>
public sealed class BackstabCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "backstab" };

	public override string Usage => "backstab [target]";

	public override string Description => "stab an unaware opponent from behind";

	protected override void InternalExecute(CommandContext context)
	{
		var ability = context.EnsurePhysical("backstab");
		if (ability is null)
			return;

		if (context.Actor is not Player player)
			return;

		if (!AbilityHelper.HasStabWeapon(player))
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return;
		}

		var count = player.CreatureStats.BackstabCount;
		var chances = new int[Math.Max(count, 0)];
		for (var i = 0; i < chances.Length; i++)
			chances[i] = 95 - (i * 20);

		context.UseAbility(ability, context.Argument, AbilityHelper.WeaponBlows, chances);
	}
}

