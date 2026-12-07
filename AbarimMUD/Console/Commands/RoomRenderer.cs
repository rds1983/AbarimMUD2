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
			var color = creature is Player ? Ansi.BoldYellow : Ansi.Yellow;
			context.WriteLine(context.Color(Describe(creature, context.Actor), color));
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

	/// <summary>
	/// How a creature appears in the room: while fighting it is shown as "X is fighting Y",
	/// otherwise its usual idle description. Opponents that are the viewer are named "you".
	/// </summary>
	private static string Describe(Creature creature, Creature viewer)
	{
		if (creature.ActiveFight is { } fight)
		{
			var opponents = fight.OpponentsOf(creature)
				.Where(opponent => opponent.IsAlive)
				.Select(opponent => ReferenceEquals(opponent, viewer) ? "you" : opponent.Name)
				.ToList();

			if (opponents.Count > 0)
				return $"{creature.Name} is fighting {JoinNames(opponents)}.";
		}

		return creature.GetRoomDescription();
	}

	/// <summary>Joins names as "a", "a and b", or "a, b and c".</summary>
	private static string JoinNames(IReadOnlyList<string> names) => names.Count switch
	{
		1 => names[0],
		2 => $"{names[0]} and {names[1]}",
		_ => $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}",
	};
}
