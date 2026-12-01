namespace AbarimMUD.Console.Commands;

public sealed class HelpCommand : BaseCommand
{
	private readonly IReadOnlyList<BaseCommand> _allCommands;

	public HelpCommand(IReadOnlyList<BaseCommand> allCommands)
	{
		_allCommands = allCommands ?? throw new ArgumentNullException(nameof(allCommands));
	}

	public override IReadOnlyCollection<string> Names { get; } = new[] { "help", "h", "?" };

	public override string Usage => "help (h, ?)";

	public override string Description => "show this list of commands";

	public override async Task ExecuteAsync(CommandContext context)
	{
		await context.WriteLineAsync(string.Empty);
		await context.WriteLineAsync(context.Color("Available commands:", Ansi.BoldCyan));

		foreach (var command in _allCommands.OrderBy(c => c.Usage, StringComparer.Ordinal))
		{
			await context.WriteLineAsync(
				$"  {command.Usage,-44}- {command.Description}");
		}

		await context.WriteLineAsync(string.Empty);
	}
}
