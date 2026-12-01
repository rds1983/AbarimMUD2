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

        foreach (var room in _rooms.Values)
        {
            foreach (var (direction, targetRoomId) in room.Exits)
            {
                if (!_rooms.ContainsKey(targetRoomId))
                    throw new GameDataException(
                        $"Room {room.Id} has a {direction} exit to unknown room {targetRoomId}.");
            }
        }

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
