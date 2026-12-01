namespace AbarimMUD.Model;

public static class DirectionParser
{
    public static bool TryParse(string? input, out Direction direction)
    {
        direction = default;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        switch (input.Trim().ToLowerInvariant())
        {
            case "north" or "n":
                direction = Direction.North;
                return true;
            case "south" or "s":
                direction = Direction.South;
                return true;
            case "east" or "e":
                direction = Direction.East;
                return true;
            case "west" or "w":
                direction = Direction.West;
                return true;
            case "up" or "u":
                direction = Direction.Up;
                return true;
            case "down" or "d":
                direction = Direction.Down;
                return true;
            default:
                return false;
        }
    }
}
