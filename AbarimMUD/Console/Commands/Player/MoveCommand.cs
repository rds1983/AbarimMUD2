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

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor.IsFighting)
		{
			context.WriteLine(context.Color("You cannot move while fighting!", Ansi.Red));
			return;
		}

		if (!DirectionParser.TryParse(context.Command, out var direction))
			return;

		var actor = context.Actor;
		var from = context.CurrentRoom;
		var outward = direction.ToString().ToLowerInvariant();
		var inward = Movement.Opposite(direction).ToString().ToLowerInvariant();

		try
		{
			var to = Movement.Move(context.Game.World, from, direction);

			if (actor is Player)
			{
				var moveCost = context.Game.GetMoveCost(to);
				if (!actor.TrySpendMoves(moveCost))
				{
					context.WriteLine(context.Color("You are too exhausted to move.", Ansi.Red));
					return;
				}
			}

			context.TellRoom(from, $"{actor.Name} leaves {outward}.", actor);
			context.CurrentRoom = to;
			context.TellRoom(to, $"{actor.Name} arrives from {inward}.", actor);

			var enteredArea = ReferenceEquals(from.Area, to.Area) ? null : to.Area;

			context.WriteLine(context.Color($"You go {outward}.", Ansi.Gray));
			if (enteredArea is not null)
			{
				context.WriteLine(context.Color(
					$"You have entered {enteredArea.Name}.",
					Ansi.BoldYellow));
			}

			RoomRenderer.Show(context);
		}
		catch (GameActionException ex)
		{
			context.WriteLine(context.Color(ex.Message, Ansi.Red));
		}
	}
}
