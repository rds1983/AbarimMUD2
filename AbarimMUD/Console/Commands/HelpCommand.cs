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

	protected override void InternalExecute(CommandContext context)
	{
		var role = (context.Actor as Player)?.Role ?? Role.Player;

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Available commands:", Ansi.BoldCyan));

		var groups = _allCommands
			.Where(command => command.IsAvailableTo(role))
			.GroupBy(command => command.MinRole)
			.OrderByDescending(group => group.Key);

		foreach (var group in groups)
		{
			context.WriteLine(string.Empty);
			context.WriteLine(context.Color($"{group.Key} commands:", Ansi.BoldYellow));

			foreach (var command in group.OrderBy(c => c.Usage, StringComparer.Ordinal))
				context.WriteLine($"  {command.Usage,-44}- {command.Description}");
		}
	}
}
