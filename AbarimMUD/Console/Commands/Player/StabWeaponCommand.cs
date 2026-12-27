using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Chooses the stab-capable weapon backstab uses when the currently wielded weapon cannot
/// stab: <c>stabweapon dagger</c>, or <c>stabweapon off</c> to clear it.
/// </summary>
public sealed class StabWeaponCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "stabweapon" };

	public override string Usage => "stabweapon <weapon>|off";

	public override string Description => "choose the weapon backstab uses when your weapon cannot stab";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can set a stab weapon.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Choose a stab weapon or off. Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (string.Equals(argument, "off", StringComparison.OrdinalIgnoreCase))
		{
			player.StabWeapon = string.Empty;
			player.Save();
			context.WriteLine(context.Color("Stab weapon cleared.", Ansi.Green));
			return;
		}

		var ability = context.EnsurePhysical("backstab");
		if (ability is null)
			return;

		if (player.CreatureStats.BackstabCount < 1)
		{
			context.WriteLine(context.Color("You need backstab training first.", Ansi.Red));
			return;
		}

		var weapon = AbilityHelper.FindStabWeapon(player, argument, out var isWielded);
		if (weapon is null)
		{
			context.WriteLine(context.Color(
				$"You have no stab weapon matching '{argument}'.", Ansi.Red));
			return;
		}

		player.StabWeapon = argument;
		player.Save();

		var message = $"Stab weapon set to {weapon.Name}";
		if (isWielded)
			message += " (wielded)";
		context.WriteLine(context.Color(message + ".", Ansi.Green));
	}
}
