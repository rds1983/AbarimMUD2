namespace AbarimMUD.Console.Commands;

public sealed class LookCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "look", "l" };

	public override string Usage => "look (l)";

	public override string Description => "describe your current room again";

	public override Task ExecuteAsync(CommandContext context) =>
		RoomRenderer.ShowAsync(context);
}
