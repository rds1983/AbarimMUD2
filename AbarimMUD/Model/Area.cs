using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Area
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public RoomIdRange RoomIdRange { get; set; }

    public int RepopPeriodMinutes { get; set; }

    public List<Room> Rooms { get; set; } = new();

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new GameDataException("Area name must not be empty.");

        if (string.IsNullOrWhiteSpace(Description))
            throw new GameDataException($"Area '{Name}' must have a description.");

        if (RoomIdRange.From < 1)
            throw new GameDataException(
                $"Area '{Name}' room id range must start at 1 or greater but was {RoomIdRange.From}.");

        if (RoomIdRange.To < RoomIdRange.From)
            throw new GameDataException(
                $"Area '{Name}' room id range end {RoomIdRange.To} is before its start {RoomIdRange.From}.");

        if (RepopPeriodMinutes <= 0)
            throw new GameDataException(
                $"Area '{Name}' repop period must be positive but was {RepopPeriodMinutes} minutes.");

        if (Rooms is null)
            throw new GameDataException($"Area '{Name}' must define a rooms array.");

        var roomIds = new HashSet<int>();
        foreach (var room in Rooms)
        {
            room.Validate();

            if (!RoomIdRange.Contains(room.Id))
                throw new GameDataException(
                    $"Area '{Name}' room {room.Id} is outside the area's room id range " +
                    $"{RoomIdRange.From}-{RoomIdRange.To}.");

            if (!roomIds.Add(room.Id))
                throw new GameDataException($"Area '{Name}' defines room id {room.Id} more than once.");
        }
    }
}
