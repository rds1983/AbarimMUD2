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

	public override async Task ExecuteAsync(CommandContext context)
	{
		if (!DirectionParser.TryParse(context.Command, out var direction))
			return;

		try
		{
			context.CurrentRoom = Movement.Move(context.Game.World, context.CurrentRoom, direction);
			await RoomRenderer.ShowAsync(context);
		}
		catch (GameActionException ex)
		{
			await context.WriteLineAsync(context.Color(ex.Message, Ansi.Red));
		}
	}
}
