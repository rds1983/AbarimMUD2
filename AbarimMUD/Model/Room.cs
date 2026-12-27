using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Room
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// The room's terrain type. Matches an entry in <c>Data/moveCosts.json</c> to
	/// determine the movement cost of entering the room.
	/// </summary>
	public RoomType Type { get; set; } = RoomType.Indoor;

	/// <summary>Marks a room of special interest (a shop, guild, tavern and so on). Tools such
	/// as the map exporter highlight special rooms.
	/// </summary>
	public bool IsSpecial { get; set; }

	/// <summary>
	/// The area this room belongs to, assigned when the world is built; not serialized.
	/// </summary>
	[JsonIgnore]
	public Area? Area { get; internal set; }

	/// <summary>
	/// Exits to neighbouring rooms. Loaded as stubs holding only a room id, then resolved
	/// by <see cref="World"/> to the real rooms.
	/// </summary>
	[JsonConverter(typeof(ExitsJsonConverter))]
	public Dictionary<Direction, Room> Exits { get; set; } = new();

	/// <summary>
	/// The mobile spawns declared in this room. Loaded as slots holding only a mobile id,
	/// then resolved by <see cref="Game"/> to the real mobiles.
	/// </summary>
	[JsonConverter(typeof(MobileSpawnsJsonConverter))]
	public List<MobileSpawnSlot> MobileSpawns { get; set; } = new();

	/// <summary>Adds a spawn slot referring to a global mobile by id (resolved later).</summary>
	public void AddMobileSpawn(string mobileId)
	{
		MobileSpawns.Add(new MobileSpawnSlot { MobileId = mobileId });
	}

	/// <summary>Adds a spawn slot referring to an area mobile by its numeric id.</summary>
	public void AddAreaMobileSpawn(int areaMobileId)
	{
		MobileSpawns.Add(new MobileSpawnSlot { AreaMobileId = areaMobileId });
	}

	public void Validate()
	{
		if (Id < 1)
			throw new GameDataException($"Room id must be positive but was {Id}.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Room {Id} must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Room {Id} must have a description.");

		if (!Enum.IsDefined(Type))
			throw new GameDataException($"Room {Id} has an invalid type '{Type}'.");

		if (Exits is null)
			throw new GameDataException($"Room {Id} must define an exits object.");

		foreach (var (direction, target) in Exits)
		{
			if (target is null || target.Id < 1)
				throw new GameDataException(
					$"Room {Id} has a {direction} exit to invalid room.");
		}

		if (MobileSpawns is null)
			throw new GameDataException($"Room {Id} must define a mobileSpawns array.");

		foreach (var slot in MobileSpawns)
		{
			if (slot is null)
				throw new GameDataException($"Room {Id} has a null mobile spawn.");

			var hasGlobal = !string.IsNullOrWhiteSpace(slot.MobileId);
			var hasArea = slot.AreaMobileId is not null;

			if (hasGlobal == hasArea)
				throw new GameDataException(
					$"Room {Id} has a mobile spawn that must name exactly one mobile (global id or area id).");

			if (hasArea && slot.AreaMobileId < 1)
				throw new GameDataException($"Room {Id} has an invalid area mobile id {slot.AreaMobileId}.");
		}
	}
}
