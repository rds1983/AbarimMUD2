namespace AbarimMUD.Console.Commands;

public sealed class QuitCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "quit", "logout" };

	/// <summary>Quitting must be typed in full (it cannot be shortened).</summary>
	public override bool AllowsPrefixMatch => false;

	public override string Usage => "quit";

	public override string Description => "leave the game";

	public override bool IsTerminating => true;

	protected override void InternalExecute(CommandContext context)
	{
	}
}
