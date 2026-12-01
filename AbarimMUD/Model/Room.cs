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

	[JsonConverter(typeof(ExitsJsonConverter))]
	public Dictionary<Direction, int> Exits { get; set; } = new();

	/// <summary>
	/// Symbolic ids of mobiles that spawn in this room (for example <c>grayWolf</c>).
	/// </summary>
	public List<string> MobileSpawns { get; set; } = new();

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

		foreach (var (direction, targetRoomId) in Exits)
		{
			if (targetRoomId < 1)
				throw new GameDataException(
					$"Room {Id} has a {direction} exit to invalid room id {targetRoomId}.");
		}

		if (MobileSpawns is null)
			throw new GameDataException($"Room {Id} must define a mobileSpawns array.");

		foreach (var mobileId in MobileSpawns)
		{
			if (string.IsNullOrWhiteSpace(mobileId))
				throw new GameDataException($"Room {Id} has a blank mobile spawn id.");
		}
	}
}
