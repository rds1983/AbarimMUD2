namespace AbarimMUD.Model;

/// <summary>
/// A live player in the world. It pairs a <see cref="Player"/> with the room they
/// currently occupy, so other players present can be listed in the room view.
/// </summary>
public sealed class PlayerInstance
{
	public PlayerInstance(Player player, Room currentRoom)
	{
		Player = player ?? throw new ArgumentNullException(nameof(player));
		CurrentRoom = currentRoom ?? throw new ArgumentNullException(nameof(currentRoom));
	}

	/// <summary>The player this instance represents.</summary>
	public Player Player { get; }

	/// <summary>The room the player is currently in.</summary>
	public Room CurrentRoom { get; private set; }

	/// <summary>The text shown for this player in the room view.</summary>
	public string GetRoomDescription() => $"{Player.Name} is here.";

	/// <summary>Places the player in <paramref name="room"/>.</summary>
	public void MoveTo(Room room)
	{
		CurrentRoom = room ?? throw new ArgumentNullException(nameof(room));
	}
}
