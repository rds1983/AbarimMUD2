namespace AbarimMUD.Model;

public static class Movement
{
	public static Room Move(World world, Room from, Direction direction)
	{
		ArgumentNullException.ThrowIfNull(world);
		ArgumentNullException.ThrowIfNull(from);

		if (!from.Exits.TryGetValue(direction, out var targetRoomId))
			throw new GameActionException(
				$"You can't go {direction.ToString().ToLowerInvariant()} from here.");

		return world.GetRoom(targetRoomId);
	}

	/// <summary>The direction opposite to <paramref name="direction"/>.</summary>
	public static Direction Opposite(Direction direction) => direction switch
	{
		Direction.North => Direction.South,
		Direction.South => Direction.North,
		Direction.East => Direction.West,
		Direction.West => Direction.East,
		Direction.Up => Direction.Down,
		Direction.Down => Direction.Up,
		_ => throw new ArgumentOutOfRangeException(nameof(direction)),
	};
}
