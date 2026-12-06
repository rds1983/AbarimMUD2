using AbarimMUD.Model;

namespace AbarimMUD.Console;

/// <summary>
/// Renders the single-line status prompt shown after a batch of output: the player's
/// maximum hit points, mana and movement points, for example <c>1084hp 596ma 438mv -&gt;</c>.
/// </summary>
public static class PromptRenderer
{
	public static string Render(PlayerInstance player, bool supportsColor)
	{
		ArgumentNullException.ThrowIfNull(player);

		string Paint(string text, string color) => supportsColor ? Ansi.Wrap(text, color) : text;

		string Stat(int value, int max, string unit) =>
			Paint(value.ToString(), ColorFor(value, max)) + Paint(unit, Ansi.White);

		return string.Join(' ', [
			Stat(player.CurrentHitpoints, player.MaxHitpoints, "hp"),
			Stat(player.CurrentMana, player.MaxMana, "ma"),
			Stat(player.CurrentMoves, player.MaxMoves, "mv"),
			Paint("->", Ansi.Gray),
		]);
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
			< 0.50 => Ansi.BoldRed,
			< 0.75 => Ansi.Yellow,
			_ => Ansi.Green,
		};
	}
}
