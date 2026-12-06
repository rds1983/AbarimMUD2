namespace AbarimMUD.Console.Commands;

/// <summary>
/// Speaks to everyone in the same room: <c>say hello, room dwellers</c>. The speaker sees
/// "You say, '...'"; each other player present sees "&lt;name&gt; says, '...'".
/// </summary>
public sealed class SayCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "say" };

	public override string Usage => "say <message>";

	public override string Description => "speak to everyone in the room";

	public override void Execute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color("Say what?", Ansi.Red));
			return;
		}

		var line = $"{context.Actor.Name} says, '{context.Argument}'";
		context.TellRoom(context.CurrentRoom, line, context.Actor);
		context.WriteLine(context.Color($"You say, '{context.Argument}'", Ansi.Gray));
	}
}
