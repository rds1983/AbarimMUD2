using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// One declared mobile spawn in a room. The slot references the mobile it spawns (loaded
/// as a stub by id, then resolved by <see cref="Game"/>) and holds the live
/// <see cref="Instance"/> while that mobile is present. When the mobile is removed
/// (killed), <see cref="Instance"/> becomes <c>null</c> and the slot is empty again,
/// ready to be repopulated.
/// </summary>
public sealed class MobileSpawnSlot
{
	/// <summary>The mobile this slot spawns. Holds only the id until resolved.</summary>
	[JsonConverter(typeof(MobileRefConverter))]
	public Mobile Mobile { get; set; } = new();

	/// <summary>The room this spawn belongs to; set when the area is built.</summary>
	[JsonIgnore]
	public Room? Room { get; set; }

	/// <summary>The live mobile occupying this slot, or <c>null</c> when it is empty.</summary>
	[JsonIgnore]
	public MobileInstance? Instance { get; set; }

	[JsonIgnore]
	public bool IsEmpty => Instance is null;
}
