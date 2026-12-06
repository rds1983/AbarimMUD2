namespace AbarimMUD.Model;

/// <summary>
/// One declared mobile spawn in an area. A slot keeps the mobile id and spawn room and
/// holds the live <see cref="Instance"/> while that mobile is present. When the mobile is
/// removed (killed), <see cref="Instance"/> becomes <c>null</c> and the slot is empty
/// again, ready to be repopulated.
/// </summary>
public sealed class MobileSpawnSlot
{
	public MobileSpawnSlot(Room room, string mobileId)
	{
		Room = room ?? throw new ArgumentNullException(nameof(room));
		ArgumentException.ThrowIfNullOrWhiteSpace(mobileId);
		MobileId = mobileId;
	}

	/// <summary>The room this spawn belongs to.</summary>
	public Room Room { get; }

	/// <summary>Symbolic id of the mobile this slot spawns.</summary>
	public string MobileId { get; }

	/// <summary>The live mobile occupying this slot, or <c>null</c> when it is empty.</summary>
	public MobileInstance? Instance { get; set; }

	public bool IsEmpty => Instance is null;
}
