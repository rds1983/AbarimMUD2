using AbarimMUD.Console;
using AbarimMUD.Console.Commands;

namespace AbarimMUD.Tests;

public class CommandResolverTests
{
	private static IReadOnlyList<BaseCommand> Commands() => new List<BaseCommand>
	{
		new ScoreCommand(),
		new SayCommand(),
		new WearCommand(),
		new MoveCommand(),
	};

	[Fact]
	public void Resolve_ExactAliasWins()
	{
		// "n" is an exact alias of north even though it is also a prefix of nothing else.
		var result = CommandResolver.Resolve(Commands(), "n");

		Assert.NotNull(result.Command);
		Assert.IsType<MoveCommand>(result.Command);
	}

	[Fact]
	public void Resolve_PrefixMatches()
	{
		Assert.IsType<ScoreCommand>(CommandResolver.Resolve(Commands(), "sco").Command);
		Assert.IsType<SayCommand>(CommandResolver.Resolve(Commands(), "sa").Command);
	}

	[Fact]
	public void Resolve_ReportsAmbiguity()
	{
		// "re" prefixes both "recall" and "remove".
		var commands = new List<BaseCommand> { new RecallCommand(), new RemoveCommand() };
		var result = CommandResolver.Resolve(commands, "re");

		Assert.Null(result.Command);
		Assert.True(result.IsAmbiguous);
		Assert.Equal(2, result.Ambiguous.Count);
	}

	[Fact]
	public void Resolve_UnknownWhenNoMatch()
	{
		var result = CommandResolver.Resolve(Commands(), "zzz");

		Assert.Null(result.Command);
		Assert.False(result.IsAmbiguous);
	}

	[Fact]
	public void Resolve_ExactOnlyCommandIsNotShortened()
	{
		var commands = new List<BaseCommand> { new QuitCommand() };

		// The full word works...
		Assert.IsType<QuitCommand>(CommandResolver.Resolve(commands, "quit").Command);
		Assert.IsType<QuitCommand>(CommandResolver.Resolve(commands, "logout").Command);

		// ...but neither a prefix of "quit" nor "q" does.
		Assert.Null(CommandResolver.Resolve(commands, "qui").Command);
		Assert.Null(CommandResolver.Resolve(commands, "q").Command);
	}

	[Fact]
	public void ExactOnlyPrefixMatches_FindsShortenedExactOnlyCommands()
	{
		var commands = new List<BaseCommand> { new QuitCommand(), new ScoreCommand() };

		// "qui" is a prefix of the exact-only "quit".
		var matches = CommandResolver.ExactOnlyPrefixMatches(commands, "qui");
		Assert.Single(matches);
		Assert.IsType<QuitCommand>(matches[0]);

		// "sco" belongs to a prefix-matchable command, so it is not reported.
		Assert.Empty(CommandResolver.ExactOnlyPrefixMatches(commands, "sco"));
	}
}
