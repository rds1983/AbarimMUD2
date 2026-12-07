using System.Text;
using System.Text.RegularExpressions;

namespace AbarimMUD.Console;

/// <summary>
/// A tiny rich-text markup: <c>[style]text[/style]</c>, where style is one of
/// <c>red</c>, <c>green</c>, <c>yellow</c>, <c>blue</c>, <c>magenta</c>, <c>cyan</c>,
/// <c>white</c>, <c>gray</c>, <c>bold</c>, <c>boldred</c>, <c>boldgreen</c>,
/// <c>boldyellow</c> or <c>boldcyan</c>. Tags may nest and are case-insensitive. Clients
/// without colour get the tags stripped; unknown tags are left as literal text.
/// </summary>
public static class RichText
{
	private static readonly Regex TagPattern = new(
		@"\[(?<close>/)?(?<name>boldred|boldgreen|boldyellow|boldcyan|bold|red|green|yellow|blue|magenta|cyan|white|gray)\]",
		RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Dictionary<string, string> Styles = new(StringComparer.OrdinalIgnoreCase)
	{
		["red"] = Ansi.Red,
		["green"] = Ansi.Green,
		["yellow"] = Ansi.Yellow,
		["blue"] = Ansi.Blue,
		["magenta"] = Ansi.Magenta,
		["cyan"] = Ansi.Cyan,
		["white"] = Ansi.White,
		["gray"] = Ansi.Gray,
		["bold"] = Ansi.Bold,
		["boldred"] = Ansi.BoldRed,
		["boldgreen"] = Ansi.BoldGreen,
		["boldyellow"] = Ansi.BoldYellow,
		["boldcyan"] = Ansi.BoldCyan,
	};

	/// <summary>
	/// Expands the markup in <paramref name="text"/>. When <paramref name="supportsColor"/> is
	/// false the recognised tags are removed and the text is returned plain.
	/// </summary>
	public static string Render(string? text, bool supportsColor)
	{
		if (string.IsNullOrEmpty(text))
			return string.Empty;

		var result = new StringBuilder(text.Length);
		var stack = new List<string>();
		var position = 0;

		foreach (Match match in TagPattern.Matches(text))
		{
			result.Append(text, position, match.Index - position);
			position = match.Index + match.Length;

			var name = match.Groups["name"].Value;
			if (!Styles.ContainsKey(name))
			{
				// Not a style we know: keep the tag as ordinary text.
				result.Append(match.Value);
				continue;
			}

			if (!supportsColor)
				continue;

			if (match.Groups["close"].Success)
			{
				var index = stack.FindLastIndex(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase));
				if (index < 0)
					continue;

				stack.RemoveRange(index, stack.Count - index);
			}
			else
			{
				stack.Add(name);
			}

			// Reset and re-apply so nested styles restore correctly.
			result.Append(Ansi.Reset);
			foreach (var style in stack)
				result.Append(Styles[style]);
		}

		result.Append(text, position, text.Length - position);

		if (supportsColor && stack.Count > 0)
			result.Append(Ansi.Reset);

		return result.ToString();
	}
}
