using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Chooses the stab-capable weapon backstab temporarily switches to.</summary>
internal sealed class StabWeaponSetting : PlayerSetting
{
	public override string Name => "stabweapon";

	public override string Description =>
		"The stab-capable weapon backstab switches to when your weapon cannot stab.";

	public override string Usage => "options stabweapon <weapon|off>";

	public override string GetValue(Player player) =>
		string.IsNullOrWhiteSpace(player.StabWeapon) ? "none" : player.StabWeapon;

	public override void Set(CommandContext context, Player player, string value)
	{
		if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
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

		var weapon = AbilityHelper.FindStabWeapon(player, value, out var isWielded);
		if (weapon is null)
		{
			context.WriteLine(context.Color(
				$"You have no stab weapon matching '{value}'.", Ansi.Red));
			return;
		}

		player.StabWeapon = value;
		player.Save();

		var message = $"Stab weapon set to {weapon.Name}";
		if (isWielded)
			message += " (wielded)";
		context.WriteLine(context.Color(message + ".", Ansi.Green));
	}
}
