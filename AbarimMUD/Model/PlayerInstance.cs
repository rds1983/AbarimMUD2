namespace AbarimMUD.Model;

/// <summary>
/// A live player in the world. It pairs a <see cref="Model.Player"/> with the room they
/// currently occupy, so other players present can be listed in the room view.
/// </summary>
public sealed class PlayerInstance : Creature
{
	public PlayerInstance(Player player, Room currentRoom)
		: base(currentRoom)
	{
		Player = player ?? throw new ArgumentNullException(nameof(player));
	}

	/// <summary>The player this instance represents.</summary>
	public Player Player { get; }

	public override string Name => Player.Name;

	/// <summary>The text shown for this player in the room view.</summary>
	public override string GetRoomDescription() => $"{Player.Name} is here.";
}
