namespace AbarimMUD.Model;

/// <summary>
/// Something alive in the world — a player or a mobile. A creature owns the room it is in
/// and can move between rooms, so the same commands can be run for any creature.
/// </summary>
public abstract class Creature
{
	protected Creature(Room currentRoom)
	{
		CurrentRoom = currentRoom ?? throw new ArgumentNullException(nameof(currentRoom));
	}

	/// <summary>A short name used in messages and lookups.</summary>
	public abstract string Name { get; }

	/// <summary>True when <paramref name="keyword"/> refers to this creature.</summary>
	public abstract bool MatchesKeyword(string keyword);

	/// <summary>The words that refer to this creature (its keywords).</summary>
	public abstract IReadOnlyList<string> Keywords { get; }

	/// <summary>Description shown when the creature is examined; may be empty.</summary>
	public abstract string? LookDescription { get; }

	/// <summary>The room the creature is currently in.</summary>
	public Room CurrentRoom { get; private set; }

	/// <summary>The text shown for this creature in the room view.</summary>
	public abstract string GetRoomDescription();

	/// <summary>Places the creature in <paramref name="room"/>.</summary>
	public void MoveTo(Room room)
	{
		CurrentRoom = room ?? throw new ArgumentNullException(nameof(room));
	}

	/// <summary>
	/// Moves the creature through an exit of its current room. Returns false and leaves it
	/// where it was when the room has no exit in that direction.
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
