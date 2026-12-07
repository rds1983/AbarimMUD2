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
	private bool _promptPending;
	private readonly CommandLagQueue _commandLag = new();

	public GameSession(IClientConnection connection, string remoteAddress = "unknown")
	{
		Connection = connection ?? throw new ArgumentNullException(nameof(connection));
		RemoteAddress = string.IsNullOrWhiteSpace(remoteAddress) ? "unknown" : remoteAddress;
		Commands = CreateCommands();
	}

	private static Game Game => GameContext.Game;

	public IClientConnection Connection { get; }

	/// <summary>The client's IP address, for staff notifications.</summary>
	public string RemoteAddress { get; }

	public Logger Logger { get; } = LogManager.GetCurrentClassLogger();

	public IReadOnlyList<BaseCommand> Commands { get; }

	public Account? Account { get; set; }

	/// <summary>The player this session controls while in the game, or <c>null</c> when not playing.</summary>
	public Player? Player { get; private set; }

	/// <summary>The room the player is in, or <c>null</c> when not playing.</summary>
	public Room? CurrentRoom => Player?.CurrentRoom;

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
			new KillCommand(),
			new KickCommand(),
			new BackstabCommand(),
			new CircleStabCommand(),
			new FightSkillCommand(),
			new ConsiderCommand(),
			new RecallCommand(),
			new LookCommand(),
			new ScoreCommand(),
			new SkillsCommand(),
			new AbilitiesCommand(),
			new EquipmentCommand(),
			new InventoryCommand(),
			new WearCommand(),
			new RemoveCommand(),
			new NameCommand(),
			new SayCommand(),
			new TellCommand(),
			new GossipCommand(),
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
			// The settings loader resolves the default player to the real one, or throws
			// at startup, so it cannot be missing here.
			var player = defaultPlayer;

			// If the default player is already in the game, fall back to the normal
			// login flow instead of taking over their session silently.
			if (player.Session is not null)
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

		var trimmed = line.Trim();
		if (trimmed.Length == 0)
		{
			if (!_commandLag.IsLocked)
				CurrentHandler?.Process(string.Empty);
			return;
		}

		_commandLag.Submit(trimmed, command => CurrentHandler?.Process(command));
	}

	/// <summary>True while the session is holding incoming commands behind a lag.</summary>
	public bool IsCommandLagActive => _commandLag.IsLocked;

	/// <summary>
	/// Holds this session's commands for <paramref name="lag"/>; input arriving in the meantime
	/// is queued and runs once the lag ends.
	/// </summary>
	public void DelayCommands(TimeSpan lag) => _commandLag.Delay(lag);

	/// <summary>Runs queued commands whose lag has expired. Called every server pulse.</summary>
	public void Tick()
	{
		if (!IsActive)
			return;

		_commandLag.RunPending(command => CurrentHandler?.Process(command));
	}

	/// <summary>
	/// Called when the connection drops. The player is left in the world at their current
	/// room (and keeps regenerating) so reconnecting resumes where they were; only an
	/// explicit logout removes them.
	/// </summary>
	public void Disconnect(string reason = "lost link")
	{
		var player = Player;
		if (player is not null && ReferenceEquals(player.Session, this))
		{
			NotifyStaff($"{player.Name} has {reason} from {RemoteAddress}.");
			player.Session = null;
		}

		Log?.WriteOutput($"=== {player?.Name} left the game ===");
		Log?.Dispose();
		Log = null;
		Player = null;

		_commandLag.Clear();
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
		Player = Game.AddPlayerInstance(player, room);
		player.Session = this;
		player.LastLoginDateTime = DateTime.UtcNow;
		GameContext.Store.SavePlayer(player.Account.Name, player);

		Log = new PlayerLog(GameContext.Store.DataDirectory, player.Account.Name, player.Name);
		Log.WriteOutput($"=== {player.Name} entered the game ===");

		NotifyStaff(existing is not null
			? $"{player.Name} has reconnected from {RemoteAddress}."
			: $"{player.Name} has entered the game from {RemoteAddress}.");

		CurrentHandler = new GameHandler(this, returnToMenu);
		Prompt();
	}

	public void EndGameplay(string reason = "left the game")
	{
		_commandLag.Clear();

		if (Log is null)
			return;

		var player = Player;
		if (player is not null)
		{
			// Only clean up the world if this session still controls the player. When a
			// newer session has taken over, the player must stay in the world.
			if (ReferenceEquals(player.Session, this))
			{
				Game.RemovePlayerInstance(player);
				player.Session = null;
				NotifyStaff($"{player.Name} has {reason} from {RemoteAddress}.");
			}
		}

		Log.WriteOutput($"=== {player?.Name} left the game ===");
		Log.Dispose();
		Log = null;
		Player = null;
	}

	/// <summary>
	/// Sends <paramref name="message"/> to every builder or higher who is in the game,
	/// excluding the player this session controls.
	/// </summary>
	private void NotifyStaff(string message)
	{
		var self = Player;
		foreach (var instance in Game.PlayerInstances)
		{
			if (ReferenceEquals(instance, self))
				continue;
			if (instance.Role < Role.Builder)
				continue;

			instance.Session?.SendExternal(message);
		}
	}

	/// <summary>
	/// Sends an external message (for example a staff notice or a message from another
	/// player) and, when the recipient is in the world, the status prompt after it.
	/// </summary>
	public void SendExternal(string line)
	{
		SendLine(line);
		Prompt();
	}

	/// <summary>
	/// Sends several external lines as one batch, with a single status prompt after them all
	/// unless <paramref name="prompt"/> is false (for example when the recipient is the player
	/// running a command, who is prompted by the game loop).
	/// </summary>
	public void SendExternalBatch(IEnumerable<string> lines, bool prompt = true)
	{
		ArgumentNullException.ThrowIfNull(lines);

		var wrote = false;
		foreach (var line in lines)
		{
			SendLine(line);
			wrote = true;
		}

		if (wrote && prompt)
			Prompt();
	}

	/// <summary>
	/// Shows the status prompt (hit points, mana, moves) when a player is in the world.
	/// Call it after a complete batch of output so the prompt ends the batch.
	/// </summary>
	public void Prompt()
	{
		if (Player is null)
			return;

		TerminatePrompt();
		Connection.SendLine(string.Empty);
		Connection.Send(PromptRenderer.Render(Player, Connection.SupportsColor));
		_promptPending = true;
	}

	public void End()
	{
		_commandLag.Clear();
		IsActive = false;
	}

	public void Send(string text)
	{
		TerminatePrompt();
		Log?.WriteOutput(Ansi.Strip(text));
		Connection.Send(text);
	}

	public void SendLine(string text = "")
	{
		TerminatePrompt();
		Log?.WriteOutput(Ansi.Strip(text));
		Connection.SendLine(text);
	}

	/// <summary>
	/// The prompt is drawn without a trailing newline so it sits at the cursor. Any output
	/// that follows it must first start a fresh line.
	/// </summary>
	private void TerminatePrompt()
	{
		if (!_promptPending)
			return;

		Connection.SendLine(string.Empty);
		_promptPending = false;
	}

	public string Color(string text, string color) =>
		Connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
