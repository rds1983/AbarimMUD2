using AbarimMUD;
using AbarimMUD.Data;
using NLog;

LogManager.Setup().LoadConfigurationFromFile("nlog.config");
var logger = LogManager.GetCurrentClassLogger();

try
{
    var dataDirectory = LocateDataDirectory();
    logger.Info("Loading game data from {DataDirectory}", dataDirectory);

    var world = new WorldLoader(dataDirectory).Load();
    logger.Info(
        "Loaded {AreaCount} area(s) and {RoomCount} room(s).",
        world.Areas.Count,
        world.Rooms.Count);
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
