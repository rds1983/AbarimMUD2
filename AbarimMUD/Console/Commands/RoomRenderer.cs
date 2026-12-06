using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Renders room descriptions consistently for the session and commands.
/// </summary>
public static class RoomRenderer
{
	public static void Show(CommandContext context)
	{
		var room = context.CurrentRoom;

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color(room.Name, Ansi.BoldCyan));
		context.WriteLine(string.Empty);
		context.WriteLine(room.Description);
		context.WriteLine(string.Empty);

		var creatures = context.Game
			.GetRoomCreatures(room)
			.Where(c => !ReferenceEquals(c, context.Actor))
			.ToList();
		foreach (var creature in creatures)
		{
			var color = creature is PlayerInstance ? Ansi.BoldYellow : Ansi.Yellow;
			context.WriteLine(context.Color(creature.GetRoomDescription(), color));
		}

		if (creatures.Count > 0)
			context.WriteLine(string.Empty);

		var exitNames = room.Exits.Keys
			.OrderBy(d => d)
			.Select(d => d.ToString().ToLowerInvariant())
			.ToList();

		context.WriteLine(
			exitNames.Count == 0
				? context.Color("Exits: none.", Ansi.Gray)
				: context.Color($"Exits: {string.Join(", ", exitNames)}.", Ansi.BoldGreen));

		context.WriteLine(string.Empty);
	}
}
