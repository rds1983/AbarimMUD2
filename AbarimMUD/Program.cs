using AbarimMUD;
using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Networking;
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

	var loader = new GameLoader(dataDirectory);
	var game = loader.Load();
	logger.Info("Using settings file {SettingsFile}.", loader.SettingsFileUsed);
	logger.Info("Loaded {AreaCount} area(s), {RoomCount} room(s), {MobileCount} mobile(s), {AccountCount} account(s) and {PlayerCount} player(s).",
		game.World.Areas.Count,
		game.World.Rooms.Count,
		game.Mobiles.Count,
		game.Accounts.Count,
		game.Players.Count);
	logger.Info("Players start in room {RoomId} ('{RoomName}').", game.Settings.StartingRoomId, game.GetStartingRoom().Name);

	var store = new GameStore(dataDirectory);
	GameContext.Game = game;
	GameContext.Store = store;
	GameContext.Sessions = new SessionRegistry();
	var server = new GameServer();

	using var shutdown = new CancellationTokenSource();
	System.Console.CancelKeyPress += (_, e) =>
	{
		e.Cancel = true;
		logger.Info("Shutdown requested.");
		shutdown.Cancel();
	};

	// The server runs its pulse loop on this thread until shutdown is requested.
	server.Run(shutdown.Token);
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
