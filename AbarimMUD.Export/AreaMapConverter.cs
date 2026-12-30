using System.Drawing;
using System.Linq;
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

	/// <summary>Text color applied to mobile spawns inside rooms.</summary>
	public static readonly Color SpawnColor = Color.DarkRed;

	/// <summary>Text color applied to rooms that lead into another area.</summary>
	public static readonly Color PortalColor = Color.Blue;

	private const int PortalIdBase = 1_000_000;

	/// <summary>A short label for a mobile spawn, whether it names a global or area mobile.</summary>
	private static string SpawnLabel(
		Area area,
		MobileSpawnSlot slot,
		IReadOnlyDictionary<string, Mobile>? mobiles)
	{
		if (slot.MobileId is { } mobileId)
		{
			return mobiles is not null && mobiles.TryGetValue(mobileId, out var mobile)
				? mobile.ShortName
				: mobileId;
		}

		if (slot.AreaMobileId is { } areaMobileId)
		{
			var areaMobile = area.Mobiles.FirstOrDefault(m => m.Id == areaMobileId);
			if (!string.IsNullOrWhiteSpace(areaMobile?.ShortNameOverride))
				return areaMobile!.ShortNameOverride!;

			if (areaMobile is not null
				&& mobiles is not null
				&& mobiles.TryGetValue(areaMobile.Mobile.Id, out var baseMobile))
				return baseMobile.ShortName;

			return $"area mobile {areaMobileId}";
		}

		return "?";
	}

	public static MMBArea ToMapArea(
		Area area,
		int spawnRoomId,
		IReadOnlyDictionary<string, Mobile>? mobiles = null,
		IReadOnlyDictionary<int, string>? roomAreas = null,
		IReadOnlyDictionary<int, Room>? allRooms = null)
	{
		ArgumentNullException.ThrowIfNull(area);

		var result = new MMBArea
		{
			Name = area.Name,
			Credits = area.Description,
		};

		// Placeholder rooms standing in for rooms in other areas, keyed by target room id.
		var portals = new Dictionary<int, MMBRoom>();
		var nextPortalId = PortalIdBase;

		foreach (var room in area.Rooms)
		{
			var mapRoom = new MMBRoom(room.Id, FormatRoomLabel(room.Id, room.Name));

			if (room.Id == spawnRoomId)
				mapRoom.FrameColor = SpawnRoomColor;
			else if (room.IsSpecial)
				mapRoom.Color = SpecialRoomColor;

			foreach (var (direction, targetRoom) in room.Exits)
			{
				var targetRoomId = targetRoom.Id;
				var mapDirection = ToMapDirection(direction);

				if (roomAreas is not null
					&& roomAreas.TryGetValue(targetRoomId, out var targetArea)
					&& !string.Equals(targetArea, area.Name, StringComparison.OrdinalIgnoreCase))
				{
					if (!portals.TryGetValue(targetRoomId, out var portal))
					{
						portal = new MMBRoom(
							nextPortalId++,
							$"To {targetArea} #{targetRoomId}")
						{
							Color = PortalColor,
						};
						portals[targetRoomId] = portal;
					}

					mapRoom.Connections[mapDirection] =
						new MMBRoomConnection(mapDirection, portal.Id);

					// If the foreign room leads back to this area, wire the return so the
					// connection is drawn two-way.
					var returnDirection = FindReturnDirection(allRooms, targetRoomId, area);
					if (returnDirection is not null)
					{
						var mapReturn = ToMapDirection(returnDirection.Value);

						// The portal stands in for the foreign room, whose return exit points
						// back at whichever room of this area led to it. Multiple entrances to
						// the same foreign room share one portal; keep the first.
						if (!portal.Connections.ContainsKey(mapReturn))
							portal.Connections[mapReturn] = new MMBRoomConnection(mapReturn, room.Id);

						// Mark both halves of the pair as a two-way connection.
						mapRoom.Connections[mapDirection].ConnectionType = MMBConnectionType.TwoWay;
						portal.Connections[mapReturn].ConnectionType = MMBConnectionType.TwoWay;
					}
				}
				else
				{
					mapRoom.Connections[mapDirection] =
						new MMBRoomConnection(mapDirection, targetRoomId);
				}
			}

			if (room.MobileSpawns.Count > 0)
			{
				mapRoom.Contents = new List<MMBRoomContentRecord>();
				foreach (var slot in room.MobileSpawns)
				{
					mapRoom.Contents.Add(new MMBRoomContentRecord(SpawnLabel(area, slot, mobiles), SpawnColor));
				}
			}

			result.Add(mapRoom);
		}

		foreach (var portal in portals.Values)
			result.Add(portal);

		return result;
	}

	/// <summary>
	/// Returns the direction in which <paramref name="foreignRoomId"/> exits back into
	/// <paramref name="area"/>, or null when the connection is not two-way.
	/// </summary>
	private static Direction? FindReturnDirection(
		IReadOnlyDictionary<int, Room>? allRooms,
		int foreignRoomId,
		Area area)
	{
		if (allRooms is null || !allRooms.TryGetValue(foreignRoomId, out var foreignRoom))
			return null;

		foreach (var (direction, targetRoom) in foreignRoom.Exits)
		{
			if (area.Rooms.Any(r => r.Id == targetRoom.Id))
				return direction;
		}

		return null;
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
