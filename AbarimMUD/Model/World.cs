using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class World
{
	private readonly Dictionary<int, Room> _rooms = new();

	public World(IEnumerable<Area> areas)
	{
		ArgumentNullException.ThrowIfNull(areas);

		var areaList = new List<Area>();
		foreach (var area in areas)
		{
			ArgumentNullException.ThrowIfNull(area);
			area.Validate();
			areaList.Add(area);
		}

		foreach (var area in areaList)
		{
			foreach (var room in area.Rooms)
			{
				if (!_rooms.TryAdd(room.Id, room))
					throw new GameDataException(
						$"Room id {room.Id} is defined more than once across areas.");
			}
		}

		// Resolve each exit's stub room to the real room; reject unknown targets.
		foreach (var room in _rooms.Values)
		{
			var resolved = new Dictionary<Direction, Room>(room.Exits.Count);
			foreach (var (direction, target) in room.Exits)
			{
				if (target is null || !_rooms.TryGetValue(target.Id, out var real))
					throw new GameDataException(
						$"Room {room.Id} has a {direction} exit to unknown room {target?.Id}.");

				resolved[direction] = real;
			}

			room.Exits = resolved;
		}

		// Tag every room with its area so movement and AI can stay within an area.
		foreach (var area in areaList)
		{
			foreach (var room in area.Rooms)
				room.Area = area;
		}

		// Rooms are final now, so each area can build its mobile spawn slots.
		foreach (var area in areaList)
			area.BuildSpawnSlots();

		Areas = areaList.AsReadOnly();
		Rooms = new ReadOnlyDictionary<int, Room>(_rooms);
	}

	public IReadOnlyList<Area> Areas { get; }

	public IReadOnlyDictionary<int, Room> Rooms { get; }

	public Room GetRoom(int id) =>
		_rooms.TryGetValue(id, out var room)
			? room
			: throw new KeyNotFoundException($"No room with id {id} exists.");

	public bool TryGetRoom(int id, [NotNullWhen(true)] out Room? room) =>
		_rooms.TryGetValue(id, out room);
}
