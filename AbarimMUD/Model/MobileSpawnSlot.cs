using System.Text.Json.Serialization;

namespace AbarimMUD.Model;

/// <summary>
/// One declared mobile spawn in a room. It names either a global mobile (by string id) or an
/// area mobile (by numeric id within the area). <see cref="Definition"/> holds the resolved
/// mobile to spawn and <see cref="Instance"/> the live one while present; when the mobile is
/// removed (killed), the instance becomes <c>null</c> and the slot is empty, ready to repop.
/// </summary>
public sealed class MobileSpawnSlot
{
	/// <summary>The global mobile id, or <c>null</c> when this spawns an area mobile.</summary>
	public string? MobileId { get; set; }

	/// <summary>The area mobile id, or <c>null</c> when this spawns a global mobile.</summary>
	public int? AreaMobileId { get; set; }

	/// <summary>The area this slot belongs to; set when the area is built.</summary>
	[JsonIgnore]
	public Area? Area { get; set; }

	/// <summary>The room this spawn belongs to; set when the area is built.</summary>
	[JsonIgnore]
	public Room? Room { get; set; }

	/// <summary>The resolved mobile to spawn, or <c>null</c> until resolved.</summary>
	[JsonIgnore]
	public IMobile? Definition { get; set; }

	/// <summary>The live mobile occupying this slot, or <c>null</c> when it is empty.</summary>
	[JsonIgnore]
	public MobileInstance? Instance { get; set; }

	[JsonIgnore]
	public bool IsEmpty => Instance is null;
}
