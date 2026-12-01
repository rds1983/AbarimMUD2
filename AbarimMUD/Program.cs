using AbarimMUD;
using AbarimMUD.Data;
using NLog;

LogManager.Setup().LoadConfigurationFromFile("nlog.config");
var logger = LogManager.GetCurrentClassLogger();

try
{
    var dataDirectory = LocateDataDirectory();
    logger.Info("Loading game data from {DataDirectory}", dataDirectory);

    var game = new GameLoader(dataDirectory).Load();
    logger.Info(
        "Loaded {AreaCount} area(s), {RoomCount} room(s), {AccountCount} account(s) and {PlayerCount} player(s).",
        game.World.Areas.Count,
        game.World.Rooms.Count,
        game.Accounts.Count,
        game.Players.Count);
    logger.Info(
        "Players start in room {RoomId} ('{RoomName}').",
        game.Settings.StartingRoomId,
        game.GetStartingRoom().Name);
}
catch (GameDataException ex)
{
    logger.Error(ex, "Failed to load game data.");
    return 1;
}
finally
{
    LogManager.Shutdown();
}

return 0;

static string LocateDataDirectory()
{
    var current = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (current is not null)
    {
        var candidate = Path.Combine(current.FullName, "Data");
        if (Directory.Exists(candidate))
            return candidate;

        current = current.Parent;
    }

    throw new GameDataException("Could not locate the game data directory 'Data'.");
}
