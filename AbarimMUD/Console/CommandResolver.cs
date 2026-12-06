using AbarimMUD.Console.Commands;

namespace AbarimMUD.Console;

/// <summary>
/// Resolves a typed command word to a command. An exact alias always wins (so <c>n</c> is
/// "north"); otherwise a word matches any command one of whose names it is a prefix of.
/// When several commands match, the caller should report the ambiguity.
/// </summary>
public static class CommandResolver
{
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
}
