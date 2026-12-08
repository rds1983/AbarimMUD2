using AbarimMUD.Model;

namespace AbarimMUD.Console;

/// <summary>
/// Renders the single-line status prompt shown after a batch of output: the player's
/// maximum hit points, mana and movement points, for example <c>1084hp 596ma 438mv -&gt;</c>.
/// While fighting it also shows the remaining hit points of the target as a percentage,
/// for example <c>1084hp 596ma 438mv 63% -&gt;</c>.
/// </summary>
public static class PromptRenderer
{
	public static string Render(Player player, bool supportsColor)
	{
		ArgumentNullException.ThrowIfNull(player);

		string Paint(string text, string color) => supportsColor ? Ansi.Wrap(text, color) : text;

		string Stat(int value, int max, string unit) =>
			Paint(value.ToString(), ColorFor(value, max)) + Paint(unit, Ansi.White);

		var parts = new List<string>
		{
			Stat(player.CurrentHitpoints, player.MaxHitpoints, "hp"),
			Stat(player.CurrentMana, player.MaxMana, "ma"),
			Stat(player.CurrentMoves, player.MaxMoves, "mv"),
		};

		if (TargetHealthPercent(player) is { } targetPercent)
			parts.Add(Stat(targetPercent, 100, "%"));

		parts.Add(Paint("->", Ansi.Gray));

		return string.Join(' ', parts);
	}

	/// <summary>
	/// The percentage of hit points remaining on the opponent the player is fighting, or
	/// <c>null</c> when the player is not fighting a living opponent.
	/// </summary>
	public static int? TargetHealthPercent(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		var target = player.ActiveFight?
			.OpponentsOf(player)
			.FirstOrDefault(opponent => opponent.IsAlive && opponent.IsInWorld);

		if (target is null)
			return null;

		var max = target.MaxHitpoints;
		if (max <= 0)
			return 100;

		var percent = (int)Math.Round(
			100.0 * target.CurrentHitpoints / max, MidpointRounding.AwayFromZero);
		return Math.Clamp(percent, 0, 100);
	}

	/// <summary>
	/// The color of an attribute by how full it is: red below 25%, bold red below 50%,
	/// yellow below 75%, and green when it is nearly or completely full.
	/// </summary>
	private static string ColorFor(int value, int max)
	{
		// A zero maximum (for example a mobile's mana) is treated as full, not empty.
		var fraction = max <= 0 ? 1.0 : (double)value / max;

		return fraction switch
		{
			< 0.25 => Ansi.Red,
			< 0.50 => Ansi.Yellow,
			< 0.75 => Ansi.BoldYellow,
			_ => Ansi.Green,
		};
	}
}
