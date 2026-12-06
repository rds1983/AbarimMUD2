using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

public sealed class MoveCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[]
	{
		"north", "n", "south", "s", "east", "e", "west", "w", "up", "u", "down", "d",
	};

	public override string Usage => "north (n), south (s), east (e), west (w), up (u), down (d)";

	public override string Description => "move in that direction";

	public override void Execute(CommandContext context)
	{
		if (!DirectionParser.TryParse(context.Command, out var direction))
			return;

		try
		{
			context.CurrentRoom = Movement.Move(context.Game.World, context.CurrentRoom, direction);
			context.WriteLine(context.Color($"You go {direction.ToString().ToLowerInvariant()}.", Ansi.Gray));
			RoomRenderer.Show(context);
		}
		catch (GameActionException ex)
		{
			context.WriteLine(context.Color(ex.Message, Ansi.Red));
		}
	}
}
