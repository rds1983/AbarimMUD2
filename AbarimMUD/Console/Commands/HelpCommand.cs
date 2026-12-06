using AbarimMUD.Model;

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

	public override void Execute(CommandContext context)
	{
		var role = (context.Actor as PlayerInstance)?.Player.Role ?? Role.Player;

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Available commands:", Ansi.BoldCyan));

		foreach (var command in _allCommands
			.Where(c => c.IsAvailableTo(role))
			.OrderBy(c => c.Usage, StringComparer.Ordinal))
		{
			context.WriteLine($"  {command.Usage,-44}- {command.Description}");
		}

		context.WriteLine(string.Empty);
	}
}
