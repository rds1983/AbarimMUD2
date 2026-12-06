namespace AbarimMUD.Model;

/// <summary>
/// A live mobile in the world. It pairs a <see cref="Mobile"/> definition with the
/// room it currently occupies and its current hit points, so it can move between rooms
/// while the game runs.
/// </summary>
public sealed class MobileInstance
{
	public MobileInstance(Mobile definition, Room currentRoom)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
		CurrentRoom = currentRoom ?? throw new ArgumentNullException(nameof(currentRoom));
		Hitpoints = definition.Hitpoints;
	}

	/// <summary>The mobile definition this instance was spawned from.</summary>
	public Mobile Definition { get; }

	/// <summary>The room the mobile is currently in.</summary>
	public Room CurrentRoom { get; private set; }

	/// <summary>Remaining hit points, starting at the definition's maximum.</summary>
	public int Hitpoints { get; private set; }

	public bool IsAlive => Hitpoints > 0;

	/// <summary>The text shown for this mobile in the room view.</summary>
	public string GetRoomDescription() => Definition.GetRoomDescription();

	/// <summary>Places the mobile in <paramref name="room"/>.</summary>
	public void MoveTo(Room room)
	{
		CurrentRoom = room ?? throw new ArgumentNullException(nameof(room));
	}

	/// <summary>
	/// Moves the mobile through an exit of its current room. Returns false and leaves the
	/// mobile where it was when the room has no exit in that direction.
	/// </summary>
	public bool TryMove(World world, Direction direction)
	{
		ArgumentNullException.ThrowIfNull(world);

		if (!CurrentRoom.Exits.TryGetValue(direction, out var targetRoomId))
			return false;

		MoveTo(world.GetRoom(targetRoomId));
		return true;
	}
}
