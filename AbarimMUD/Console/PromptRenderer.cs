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

		string Stat(int value, string unit) =>
			Paint(value.ToString(), Ansi.Green) + Paint(unit, Ansi.White);

		return string.Join(' ', [
			Stat(player.CurrentHitpoints, "hp"),
			Stat(player.CurrentMana, "ma"),
			Stat(player.CurrentMoves, "mv"),
			Paint("->", Ansi.Gray),
		]);
	}
}
