using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Prevents aggressive mobiles from attacking the player when enabled.</summary>
internal sealed class IgnoreAggroSetting : PlayerSetting
{
	public override Role MinRole => Role.Builder;

	public override string Name => "ignoreAggro";

	public override string Description =>
		"Prevents aggressive mobiles from attacking you.";

	public override string Usage => "config ignoreAggro on|off";

	public override string GetValue(Player player) => player.IgnoreAggro ? "on" : "off";

	public override void Set(CommandContext context, Player player, string value)
	{
		if (string.Equals(value, "on", StringComparison.OrdinalIgnoreCase))
		{
			player.IgnoreAggro = true;
		}
		else if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
		{
			player.IgnoreAggro = false;
		}
		else
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		player.Save();
		context.WriteLine(context.Color(
			$"Ignore aggro {(player.IgnoreAggro ? "enabled" : "disabled")}.", Ansi.Green));
	}
}
