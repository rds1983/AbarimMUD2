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
}
