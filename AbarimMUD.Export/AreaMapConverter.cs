using System.Drawing;
using AbarimMUD.Model;
using MUDMapBuilder;

namespace AbarimMUD.Export;

/// <summary>
/// Converts an AbarimMUD <see cref="Area"/> into the MUDMapBuilder area model,
/// highlighting the spawn room and special rooms.
/// </summary>
public static class AreaMapConverter
{
	/// <summary>Text color applied to special rooms (shops, guilds, taverns).</summary>
	public static readonly Color SpecialRoomColor = Color.Gold;

	/// <summary>Text color applied to the area's spawn room.</summary>
	public static readonly Color SpawnRoomColor = Color.SeaGreen;

	public static MMBArea ToMapArea(Area area, int spawnRoomId)
	{
		ArgumentNullException.ThrowIfNull(area);

		var result = new MMBArea
		{
			Name = area.Name,
			Credits = area.Description,
		};

		foreach (var room in area.Rooms)
		{
			var mapRoom = new MMBRoom(room.Id, FormatRoomLabel(room.Id, room.Name));

			if (room.Id == spawnRoomId)
				mapRoom.FrameColor = SpawnRoomColor;
			else if (room.IsSpecial)
				mapRoom.Color = SpecialRoomColor;

			foreach (var (direction, targetRoomId) in room.Exits)
			{
				var mapDirection = ToMapDirection(direction);
				mapRoom.Connections[mapDirection] =
					new MMBRoomConnection(mapDirection, targetRoomId);
			}

			result.Add(mapRoom);
		}

		return result;
	}

	private static string FormatRoomLabel(int id, string name) => $"#{id}: {name}";

	private static MMBDirection ToMapDirection(Direction direction) => direction switch
	{
		Direction.North => MMBDirection.North,
		Direction.East => MMBDirection.East,
		Direction.South => MMBDirection.South,
		Direction.West => MMBDirection.West,
		Direction.Up => MMBDirection.Up,
		Direction.Down => MMBDirection.Down,
		_ => throw new ArgumentOutOfRangeException(
			nameof(direction),
			direction,
			"Unknown direction."),
	};
}
