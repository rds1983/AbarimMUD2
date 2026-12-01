using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class GameSettings
{
    public int StartingRoomId { get; set; }

    public void Validate()
    {
        if (StartingRoomId < 1)
            throw new GameDataException(
                $"Starting room id must be positive but was {StartingRoomId}.");
    }
}
