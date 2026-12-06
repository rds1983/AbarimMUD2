using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using NLog;

namespace AbarimMUD.Console;

/// <summary>
/// One player's connection. It owns the connection and shared state, and dispatches input
/// to a <see cref="Handler"/>. Switching handlers is how the session moves between login,
/// the main menu and gameplay. All synchronous — the server feeds lines via <see cref="Process"/>.
/// </summary>
public sealed class GameSession
{
	private Handler? _currentHandler;

	public GameSession(IClientConnection connection)
	{
		Connection = connection ?? throw new ArgumentNullException(nameof(connection));
		Commands = CreateCommands();
	}

	private static Game Game => GameContext.Game;

	private static SessionRegistry Sessions => GameContext.Sessions;

	public IClientConnection Connection { get; }

	public Logger Logger { get; } = LogManager.GetCurrentClassLogger();

	public IReadOnlyList<BaseCommand> Commands { get; }

	public Account? Account { get; set; }

	/// <summary>The player's live creature in the world, or <c>null</c> when not playing.</summary>
	public PlayerInstance? PlayerInstance { get; private set; }

	public Player? Player => PlayerInstance?.Player;

	/// <summary>The room the player is in, or <c>null</c> when not playing.</summary>
	public Room? CurrentRoom => PlayerInstance?.CurrentRoom;

	public PlayerLog? Log { get; set; }

	/// <summary>True while the session should stay open.</summary>
	public bool IsActive { get; private set; } = true;

	public Handler? CurrentHandler
	{
		get => _currentHandler;
		set
		{
			_currentHandler = value;
			_currentHandler?.OnSet();
		}
	}

	private static IReadOnlyList<BaseCommand> CreateCommands()
	{
		var commands = new List<BaseCommand>
		{
			new MoveCommand(),
			new LookCommand(),
			new NameCommand(),
			new QuitCommand(),
		};

		commands.Add(new ForceCommand(commands));
		commands.Add(new HelpCommand(commands));
		return commands;
	}

	/// <summary>Called once after the session is created.</summary>
	public void Start()
	{
		var defaultPlayer = Game.Settings.DefaultPlayer;
		if (defaultPlayer is not null)
		{
			if (!Game.TryGetPlayer(defaultPlayer, out var player))
			{
				SendLine(Color($"Default player '{defaultPlayer}' does not exist.", Ansi.Red));
				End();
				return;
			}

			// If the default player is already in the game, fall back to the normal
			// login flow instead of taking over their session silently.
			if (Sessions.IsInGame(player))
			{
				Logger.Info(
					"Default player '{Player}' is already in the game; using normal login.",
					player.Name);
				CurrentHandler = new LoginHandler(this);
				return;
			}

			Logger.Info("Auto-play default player '{Player}'.", player.Name);
			SendLine(Color($"Entering the world as {player.Name}.", Ansi.Green));
			EnterGameplay(player, returnToMenu: false);
			return;
		}

		CurrentHandler = new LoginHandler(this);
	}

	/// <summary>Processes one input line.</summary>
	public void Process(string line)
	{
		if (!IsActive)
			return;

		CurrentHandler?.Process(line.Trim());
	}

	/// <summary>Called when the connection drops, so the player is logged out cleanly.</summary>
	public void Disconnect()
	{
		EndGameplay();
		End();
	}

	/// <summary>
	/// Ends the session early, telling the client why. Used when a player logs in again
	/// and takes over this connection.
	/// </summary>
	public void Kick(string message)
	{
		SendLine(Color(message, Ansi.Red));
		End();
	}

	public void EnterGameplay(Player player, bool returnToMenu)
	{
		// Resume where the player already is (for example after a reconnect); only a
		// player entering the world for the first time starts at the starting room.
		var existing = Game.FindPlayerInstance(player);
		var room = existing?.CurrentRoom ?? Game.GetStartingRoom();
		PlayerInstance = Game.AddPlayerInstance(player, room);
		Sessions.Register(player, this);
		Log = new PlayerLog(GameContext.Store.DataDirectory, player.AccountName, player.Name);
		Log.WriteOutput($"=== {player.Name} entered the game ===");

		CurrentHandler = new GameHandler(this, returnToMenu);
	}

	public void EndGameplay()
	{
		if (Log is null)
			return;

		var player = Player;
		if (player is not null)
		{
			// Only clean up the world if this session still controls the player. When a
			// newer session has taken over, the player must stay in the world.
			if (ReferenceEquals(Sessions.FindSession(player), this))
			{
				Game.RemovePlayerInstance(player);
				Sessions.Unregister(player, this);
			}
		}

		Log.WriteOutput($"=== {player?.Name} left the game ===");
		Log.Dispose();
		Log = null;
		PlayerInstance = null;
	}

	public void End() => IsActive = false;

	public void Send(string text)
	{
		Log?.WriteOutput(Ansi.Strip(text));
		Connection.Send(text);
	}

	public void SendLine(string text = "")
	{
		Log?.WriteOutput(Ansi.Strip(text));
		Connection.SendLine(text);
	}

	public string Color(string text, string color) =>
		Connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
