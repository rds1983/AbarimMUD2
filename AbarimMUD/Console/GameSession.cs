using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;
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

	public GameSession(
		Game game,
		AccountService accounts,
		PlayerService players,
		IClientConnection connection,
		string dataDirectory)
	{
		Game = game ?? throw new ArgumentNullException(nameof(game));
		Accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
		Players = players ?? throw new ArgumentNullException(nameof(players));
		Connection = connection ?? throw new ArgumentNullException(nameof(connection));
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
		Commands = CreateCommands();
	}

	public Game Game { get; }

	public AccountService Accounts { get; }

	public PlayerService Players { get; }

	public IClientConnection Connection { get; }

	public string DataDirectory { get; }

	public Logger Logger { get; } = LogManager.GetCurrentClassLogger();

	public IReadOnlyList<BaseCommand> Commands { get; }

	public Account? Account { get; set; }

	public Player? Player { get; set; }

	public Room CurrentRoom { get; set; } = null!;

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
			new QuitCommand(),
		};

		var help = new HelpCommand(commands);
		commands.Add(help);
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

	public void EnterGameplay(Player player, bool returnToMenu)
	{
		Player = player;
		CurrentRoom = Game.GetStartingRoom();
		Game.AddPlayerInstance(player, CurrentRoom);
		Log = new PlayerLog(DataDirectory, player.AccountName, player.Name);
		Log.WriteOutput($"=== {player.Name} entered the game ===");

		CurrentHandler = new GameHandler(this, returnToMenu);
	}

	public void EndGameplay()
	{
		if (Log is null)
			return;

		if (Player is not null)
			Game.RemovePlayerInstance(Player);

		Log.WriteOutput($"=== {Player?.Name} left the game ===");
		Log.Dispose();
		Log = null;
		Player = null;
	}

	/// <summary>
	/// Moves the current player to <paramref name="room"/>, keeping the live world state
	/// in sync so other players see them there.
	/// </summary>
	public void MoveTo(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		CurrentRoom = room;

		if (Player is not null)
			Game.AddPlayerInstance(Player, room);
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
