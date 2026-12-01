using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class GameSettings
{
    public const int DefaultPort = 4000;

    public int StartingRoomId { get; set; }

    public int Port { get; set; } = DefaultPort;

    public void Validate()
    {
        if (StartingRoomId < 1)
            throw new GameDataException(
                $"Starting room id must be positive but was {StartingRoomId}.");

        if (Port is < 1 or > 65535)
            throw new GameDataException(
                $"Port must be between 1 and 65535 but was {Port}.");
    }
}
