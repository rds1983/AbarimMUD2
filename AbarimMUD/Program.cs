using AbarimMUD;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Services;
using NLog;

LogManager.Setup().LoadConfigurationFromFile("nlog.config");
var logger = LogManager.GetCurrentClassLogger();

if (args.Length == 0)
{
    System.Console.Error.WriteLine("Usage: AbarimMUD <data-directory>");
    return 1;
}

try
{
    var dataDirectory = Path.GetFullPath(args[0]);
    if (!Directory.Exists(dataDirectory))
        throw new GameDataException($"Data directory '{dataDirectory}' does not exist.");

    logger.Info("Loading game data from {DataDirectory}", dataDirectory);

    var game = new GameLoader(dataDirectory).Load();
    logger.Info(
        "Loaded {AreaCount} area(s), {RoomCount} room(s), {AccountCount} account(s) and {PlayerCount} player(s).",
        game.World.Areas.Count,
        game.World.Rooms.Count,
        game.Accounts.Count,
        game.Players.Count);

    var store = new GameStore(dataDirectory);
    var session = new GameSession(
        game,
        new AccountService(game, store),
        new PlayerService(game, store),
        System.Console.In,
        System.Console.Out);

    logger.Info("Players start in room {RoomId} ('{RoomName}').", game.Settings.StartingRoomId, game.GetStartingRoom().Name);
    logger.Info("Server port: {Port}.", game.Settings.Port);

    session.Run();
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
