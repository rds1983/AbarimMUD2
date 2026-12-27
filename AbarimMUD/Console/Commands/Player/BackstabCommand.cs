using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses the <c>backstab</c> ability: <c>backstab [target]</c>. Requires a stab-capable weapon
/// (or a configured stab weapon to temporarily wield) and makes up to the player's backstab
/// count attempts, the first at 95% and each later one 20% less likely.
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

		var count = player.CreatureStats.BackstabCount;
		if (count < 1)
		{
			context.WriteLine(context.Color("You need backstab training first.", Ansi.Red));
			return;
		}

		var originalWeapon = player.Equipment.Weapon;
		if (originalWeapon is not null
			&& (originalWeapon.Definition.Flags & ItemFlags.Stab) != 0)
		{
			ExecuteBackstab(context, player, ability, count);
			return;
		}

		if (string.IsNullOrWhiteSpace(player.StabWeapon))
		{
			context.WriteLine(context.Color("You need a weapon that can stab.", Ansi.Red));
			return;
		}

		var stabWeapon = AbilityHelper.FindStabWeapon(player, player.StabWeapon, out _);
		if (stabWeapon is null)
		{
			context.WriteLine(context.Color(
				$"Your stab weapon '{player.StabWeapon}' is not in your equipment or inventory.",
				Ansi.Red));
			return;
		}

		if (!context.CanUseAbility(ability, context.Argument))
			return;

		if (originalWeapon is not null)
			RemoveCommand.RemoveWorn(context, player, ItemType.EquipmentWeapon);

		if (!WearCommand.TryWear(context, player, stabWeapon))
		{
			if (originalWeapon is not null)
				WearCommand.TryWear(context, player, originalWeapon);
			return;
		}

		try
		{
			ExecuteBackstab(context, player, ability, count);
		}
		finally
		{
			RemoveCommand.RemoveWorn(context, player, ItemType.EquipmentWeapon);
			if (originalWeapon is not null)
				WearCommand.TryWear(context, player, originalWeapon);
		}
	}

	private static void ExecuteBackstab(
		CommandContext context,
		Player player,
		Ability ability,
		int count)
	{
		var chances = new int[Math.Max(count, 0)];
		for (var i = 0; i < chances.Length; i++)
			chances[i] = 95 - (i * 20);

		context.UseAbility(ability, context.Argument, AbilityHelper.WeaponBlows, chances);
	}
}

