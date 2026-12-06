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

		var mobiles = context.Game.GetRoomMobiles(room);
		foreach (var mobile in mobiles)
			context.WriteLine(context.Color(mobile.GetRoomDescription(), Ansi.Yellow));

		var otherPlayers = context.Game
			.GetRoomPlayers(room)
			.Where(p => !ReferenceEquals(p.Player, context.Player))
			.ToList();
		foreach (var player in otherPlayers)
			context.WriteLine(context.Color(player.GetRoomDescription(), Ansi.BoldYellow));

		if (mobiles.Count > 0 || otherPlayers.Count > 0)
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
