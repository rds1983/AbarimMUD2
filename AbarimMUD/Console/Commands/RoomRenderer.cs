namespace AbarimMUD.Console.Commands;

/// <summary>
/// Renders room descriptions consistently for the session and commands.
/// </summary>
public static class RoomRenderer
{
	public static async Task ShowAsync(CommandContext context)
	{
		var room = context.CurrentRoom;

		await context.WriteLineAsync(string.Empty);
		await context.WriteLineAsync(context.Color(room.Name, Ansi.BoldCyan));
		await context.WriteLineAsync(string.Empty);
		await context.WriteLineAsync(room.Description);
		await context.WriteLineAsync(string.Empty);

		var mobiles = context.Game.GetRoomMobiles(room);
		foreach (var mobile in mobiles)
			await context.WriteLineAsync(context.Color(mobile.GetRoomDescription(), Ansi.Yellow));

		if (mobiles.Count > 0)
			await context.WriteLineAsync(string.Empty);

		var exitNames = room.Exits.Keys
			.OrderBy(d => d)
			.Select(d => d.ToString().ToLowerInvariant())
			.ToList();

		await context.WriteLineAsync(
			exitNames.Count == 0
				? context.Color("Exits: none.", Ansi.Gray)
				: context.Color($"Exits: {string.Join(", ", exitNames)}.", Ansi.BoldGreen));

		await context.WriteLineAsync(string.Empty);
	}
}
