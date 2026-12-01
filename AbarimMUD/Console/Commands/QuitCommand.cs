namespace AbarimMUD.Console.Commands;

public sealed class QuitCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "quit", "q", "logout" };

	public override string Usage => "quit (q)";

	public override string Description => "leave the game";

	public override bool IsTerminating => true;

	public override Task ExecuteAsync(CommandContext context) => Task.CompletedTask;
}
