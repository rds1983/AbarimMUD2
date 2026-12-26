using AbarimMUD.Console.Commands;

namespace AbarimMUD.Console;

/// <summary>
/// Resolves a typed command word to a command. An exact alias always wins (so <c>n</c> is
/// "north"); otherwise a word matches any command one of whose names it is a prefix of.
/// When several commands match, the caller should report the ambiguity.
/// </summary>
public static class CommandResolver
{
	public const string UnknownCommandMessage =
		"Unknown command. Type 'help' for a list of commands.";

	public readonly record struct Result(BaseCommand? Command, IReadOnlyList<BaseCommand> Ambiguous)
	{
		public bool IsAmbiguous => Ambiguous.Count > 1;
	}

	public static Result Resolve(IReadOnlyList<BaseCommand> commands, string word)
	{
		if (string.IsNullOrEmpty(word))
			return new Result(null, Array.Empty<BaseCommand>());

		// An exact alias match wins outright (for example "n" for north).
		foreach (var command in commands)
		{
			if (command.Names.Any(name => string.Equals(name, word, StringComparison.OrdinalIgnoreCase)))
				return new Result(command, Array.Empty<BaseCommand>());
		}

		var matches = commands.Where(c => c.Matches(word)).ToList();
		return matches.Count == 1
			? new Result(matches[0], Array.Empty<BaseCommand>())
			: new Result(null, matches);
	}

	/// <summary>
	/// Returns the commands the word is a prefix of but which refuse to be shortened (for
	/// example typing "qui" for "quit"). The caller can tell the player to type them in full.
	/// </summary>
	public static IReadOnlyList<BaseCommand> ExactOnlyPrefixMatches(
		IReadOnlyList<BaseCommand> commands,
		string word)
	{
		if (string.IsNullOrEmpty(word))
			return Array.Empty<BaseCommand>();

		return commands
			.Where(c => !c.AllowsPrefixMatch
				&& c.Names.Any(n => n.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
			.ToList();
	}
}
