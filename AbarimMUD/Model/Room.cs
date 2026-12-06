using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Room
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// Marks a room of special interest (a shop, guild, tavern and so on). Tools such
	/// as the map exporter highlight special rooms.
	/// </summary>
	public bool IsSpecial { get; set; }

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

	/// <summary>Adds a spawn slot referring to a mobile by id (resolved later).</summary>
	public void AddMobileSpawn(string mobileId)
	{
		MobileSpawns.Add(new MobileSpawnSlot { Mobile = new Mobile { Id = mobileId } });
	}

	public void Validate()
	{
		if (Id < 1)
			throw new GameDataException($"Room id must be positive but was {Id}.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Room {Id} must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Room {Id} must have a description.");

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
			if (slot?.Mobile is null || string.IsNullOrWhiteSpace(slot.Mobile.Id))
				throw new GameDataException($"Room {Id} has a blank mobile spawn id.");
		}
	}
}
