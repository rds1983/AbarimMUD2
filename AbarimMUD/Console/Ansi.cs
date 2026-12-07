using System.Text.RegularExpressions;

namespace AbarimMUD.Console;

/// <summary>
/// ANSI SGR escape sequences used to color terminal output.
/// </summary>
public static class Ansi
{
	private static readonly Regex Pattern =
		new("\u001b\\[[0-9;]*m", RegexOptions.Compiled);

	public const string Reset = "\u001b[0m";

	public const string Bold = "\u001b[1m";
	public const string Red = "\u001b[31m";
	public const string Green = "\u001b[32m";
	public const string Yellow = "\u001b[33m";
	public const string Blue = "\u001b[34m";
	public const string Magenta = "\u001b[35m";
	public const string White = "\u001b[37m";
	public const string Cyan = "\u001b[36m";
	public const string Gray = "\u001b[90m";

	public const string BoldCyan = "\u001b[1;36m";
	public const string BoldRed = "\u001b[1;31m";
	public const string BoldYellow = "\u001b[1;33m";
	public const string BoldGreen = "\u001b[1;32m";

	public static string Wrap(string text, string color) => $"{color}{text}{Reset}";

	/// <summary>Wraps <paramref name="text"/> only when <paramref name="enabled"/> is true.</summary>
	public static string Wrap(string text, string color, bool enabled) =>
		enabled ? Wrap(text, color) : text;

	public static string Strip(string text) => Pattern.Replace(text, string.Empty);
}
