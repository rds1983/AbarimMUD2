using System.Threading.Channels;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Console;

/// <summary>
/// One player's connection. Socket reads and writes stay on the thread pool; every piece of
/// game logic that touches game state is handed to <see cref="GameLoop"/> and runs on the
/// single game thread. A command is read, queued to the loop, processed there with plain
/// method calls, and its output is queued to a single ordered writer.
/// </summary>
public sealed class GameSession
{
	private readonly Game _game;
	private readonly AccountService _accounts;
	private readonly PlayerService _players;
	private readonly IClientConnection _connection;
	private readonly GameLoop _loop;
	private readonly string _dataDirectory;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();
	private readonly IReadOnlyList<BaseCommand> _commands;
	private readonly Channel<string> _output = Channel.CreateUnbounded<string>();

	private volatile PlayerLog? _activeLog;

	public GameSession(
		Game game,
		AccountService accounts,
		PlayerService players,
		IClientConnection connection,
		GameLoop loop,
		string dataDirectory)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
		_players = players ?? throw new ArgumentNullException(nameof(players));
		_connection = connection ?? throw new ArgumentNullException(nameof(connection));
		_loop = loop ?? throw new ArgumentNullException(nameof(loop));
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		_dataDirectory = dataDirectory;
		_commands = CreateCommands();
	}

	private static IReadOnlyList<BaseCommand> CreateCommands()
	{
		var commands = new List<BaseCommand>
		{
			new MoveCommand(),
			new LookCommand(),
			new QuitCommand(),
		};

		// Help lists every command, including itself.
		var help = new HelpCommand(commands);
		commands.Add(help);
		return commands;
	}

	public async Task RunAsync(CancellationToken cancellationToken = default)
	{
		var writerTask = WriteOutputAsync(cancellationToken);

		try
		{
			if (_game.Settings.DefaultPlayer is not null)
			{
				await PlayDefaultPlayerAsync(cancellationToken);
				return;
			}

			while (!cancellationToken.IsCancellationRequested)
			{
				var account = await ShowWelcomeMenuAsync(cancellationToken);
				if (account is null)
					return;

				await RunAccountMenuAsync(account, cancellationToken);
			}
		}
		finally
		{
			_output.Writer.TryComplete();
			await writerTask;
		}
	}

	private async Task PlayDefaultPlayerAsync(CancellationToken cancellationToken)
	{
		if (!_game.TryGetPlayer(_game.Settings.DefaultPlayer!, out var player))
		{
			await WriteAsync(
				Color($"Default player '{_game.Settings.DefaultPlayer}' does not exist.", Ansi.Red),
				cancellationToken);
			return;
		}

		_logger.Info("Auto-play default player '{Player}'.", player.Name);
		await WriteAsync(
			Color($"Entering the world as {player.Name}.", Ansi.Green),
			cancellationToken);
		await PlayGameAsync(player, cancellationToken, returnToMenu: false);
	}

	private async Task<Account?> ShowWelcomeMenuAsync(CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			await WriteAsync("", cancellationToken);
			await WriteAsync(Color("== AbarimMUD ==", Ansi.BoldCyan), cancellationToken);
			await WriteAsync("1) Log in", cancellationToken);
			await WriteAsync("2) Register", cancellationToken);
			await WriteAsync("q) Quit", cancellationToken);
			await WriteAsync("> ", cancellationToken);

			switch (await ReadCommandAsync(cancellationToken))
			{
				case null:
				case "q" or "quit" or "exit":
					await WriteAsync("Goodbye.", cancellationToken);
					return null;
				case "1" or "login" or "l":
					var account = await PromptForAccountAsync(cancellationToken);
					if (account is not null)
						return account;
					break;
				case "2" or "register" or "r":
					var registered = await RegisterAccountAsync(cancellationToken);
					if (registered is not null)
						return registered;
					break;
				case "":
					break;
				default:
					await WriteAsync(Color("Unknown command.", Ansi.Red), cancellationToken);
					break;
			}
		}

		return null;
	}

	private async Task<Account?> RegisterAccountAsync(CancellationToken cancellationToken)
	{
		var name = await PromptAsync("Account name (blank to cancel): ", cancellationToken);
		if (string.IsNullOrWhiteSpace(name))
			return null;

		var password = await PromptAsync("Password: ", cancellationToken);

		try
		{
			var account = await _loop.InvokeAsync(
				() => _accounts.Register(name, password), cancellationToken);
			await WriteAsync(Color($"Account '{account.Name}' created.", Ansi.Green), cancellationToken);
			_logger.Info("Account '{Account}' registered.", account.Name);
			return account;
		}
		catch (GameActionException ex)
		{
			await WriteAsync(Color(ex.Message, Ansi.Red), cancellationToken);
			return null;
		}
	}

	private async Task<Account?> PromptForAccountAsync(CancellationToken cancellationToken)
	{
		var name = await PromptAsync("Account name (blank to cancel): ", cancellationToken);
		if (string.IsNullOrWhiteSpace(name))
			return null;

		var password = await PromptAsync("Password: ", cancellationToken);

		try
		{
			var account = await _loop.InvokeAsync(
				() => _accounts.Login(name, password), cancellationToken);
			_logger.Info("Account '{Account}' logged in.", account.Name);
			await WriteAsync(Color($"Welcome back, {account.Name}.", Ansi.Green), cancellationToken);
			return account;
		}
		catch (GameActionException ex)
		{
			await WriteAsync(Color(ex.Message, Ansi.Red), cancellationToken);
			return null;
		}
	}

	private async Task RunAccountMenuAsync(
		Account account,
		CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			await WriteAsync("", cancellationToken);
			await WriteAsync(Color($"== Main menu ({account.Name}) ==", Ansi.BoldCyan), cancellationToken);
			await WriteAsync("1) Play an existing player", cancellationToken);
			await WriteAsync("2) Create a new player", cancellationToken);
			await WriteAsync("q) Log out", cancellationToken);
			await WriteAsync("> ", cancellationToken);

			switch (await ReadCommandAsync(cancellationToken))
			{
				case null or "q" or "quit" or "logout":
					await WriteAsync("Logged out.", cancellationToken);
					return;
				case "1" or "play":
					await PlayExistingPlayerAsync(account, cancellationToken);
					break;
				case "2" or "create":
					await CreatePlayerAsync(account, cancellationToken);
					break;
				case "":
					break;
				default:
					await WriteAsync(Color("Unknown command.", Ansi.Red), cancellationToken);
					break;
			}
		}
	}

	private async Task CreatePlayerAsync(Account account, CancellationToken cancellationToken)
	{
		var name = await PromptAsync("New player name: ", cancellationToken);

		try
		{
			var player = await _loop.InvokeAsync(
				() => _players.CreatePlayer(account, name), cancellationToken);
			await WriteAsync(
				Color($"Player '{player.Name}' created with role {player.Role}.", Ansi.Green),
				cancellationToken);
		}
		catch (GameActionException ex)
		{
			await WriteAsync(Color(ex.Message, Ansi.Red), cancellationToken);
		}
	}

	private async Task PlayExistingPlayerAsync(Account account, CancellationToken cancellationToken)
	{
		var players = await _loop.InvokeAsync(
			() => _players.GetPlayers(account), cancellationToken);
		if (players.Count == 0)
		{
			await WriteAsync("You have no players yet. Create one first.", cancellationToken);
			return;
		}

		await WriteAsync("Your players:", cancellationToken);
		for (var i = 0; i < players.Count; i++)
			await WriteAsync(
				$"  {(i + 1).ToString()}) {Color(players[i].Name, Ansi.BoldYellow)} " +
				$"({players[i].Role})",
				cancellationToken);

		var selection = await PromptAsync(
			"Choose a player (blank to go back): ",
			cancellationToken);
		if (string.IsNullOrWhiteSpace(selection))
			return;

		Player? selected;
		if (int.TryParse(selection, out var index) && index >= 1 && index <= players.Count)
		{
			selected = players[index - 1];
		}
		else
		{
			selected = await _loop.InvokeAsync(
				() => _game.TryGetPlayer(selection, out var p) ? p : null,
				cancellationToken);

			if (selected is null
				|| !string.Equals(selected.AccountName, account.Name, StringComparison.OrdinalIgnoreCase))
			{
				await WriteAsync(Color("No such player.", Ansi.Red), cancellationToken);
				return;
			}
		}

		_logger.Info("Player '{Player}' started by account '{Account}'.", selected.Name, account.Name);
		await PlayGameAsync(selected, cancellationToken);
	}

	private async Task PlayGameAsync(
		Player player,
		CancellationToken cancellationToken,
		bool returnToMenu = true)
	{
		// The player's current room is only ever read or written on the game loop.
		var room = _game.GetStartingRoom();

		CommandContext CreateContext(string commandWord) => new(
			_game,
			player,
			room,
			commandWord,
			_connection,
			line => Write(line));

		await _loop.InvokeAsync(() =>
		{
			_activeLog = new PlayerLog(_dataDirectory, player.AccountName, player.Name);
			_activeLog.WriteOutput($"=== {player.Name} entered the game ===");

			RoomRenderer.Show(CreateContext(string.Empty));
		}, cancellationToken);

		try
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				var command = await ReadCommandAsync(cancellationToken);
				if (command is null)
					return;

				if (command.Length == 0)
					continue;

				var matched = _commands.FirstOrDefault(c => c.Matches(command));
				if (matched is null)
				{
					await WriteAsync(
						Color("Unknown command. Type 'help' for a list of commands.", Ansi.Red),
						cancellationToken);
					continue;
				}

				if (matched.IsTerminating)
				{
					await WriteAsync(
						returnToMenu ? "You return to the main menu." : "Goodbye.",
						cancellationToken);
					return;
				}

				// Hand the command to the game loop and wait for it to be processed.
				await _loop.InvokeAsync(() =>
				{
					var context = CreateContext(command);
					matched.Execute(context);
					room = context.CurrentRoom;
				}, cancellationToken);
			}
		}
		finally
		{
			try
			{
				await _loop.InvokeAsync(() =>
				{
					var log = _activeLog;
					_activeLog = null;
					if (log is not null)
					{
						log.WriteOutput($"=== {player.Name} left the game ===");
						log.Dispose();
					}
				});
			}
			catch (InvalidOperationException)
			{
				// The loop already stopped; the log is flushed on dispose at process exit.
				_activeLog?.Dispose();
				_activeLog = null;
			}
		}
	}

	private async Task<string> PromptAsync(string label, CancellationToken cancellationToken)
	{
		await WriteAsync(label, cancellationToken);
		return (await _connection.ReadLineAsync(cancellationToken))?.Trim() ?? string.Empty;
	}

	private async Task<string?> ReadCommandAsync(CancellationToken cancellationToken)
	{
		var line = await _connection.ReadLineAsync(cancellationToken);
		if (line is not null)
			_activeLog?.WriteInput(line.Trim());
		return line?.Trim().ToLowerInvariant();
	}

	/// <summary>Queues a line to the single ordered writer.</summary>
	private void Write(string text)
	{
		_activeLog?.WriteOutput(Ansi.Strip(text));
		_output.Writer.TryWrite(text);
	}

	/// <summary>Queues a line and yields; ordering is preserved by the single writer.</summary>
	private ValueTask WriteAsync(string text, CancellationToken cancellationToken)
	{
		_activeLog?.WriteOutput(Ansi.Strip(text));
		return _output.Writer.WriteAsync(text, cancellationToken);
	}

	private async Task WriteOutputAsync(CancellationToken cancellationToken)
	{
		try
		{
			await foreach (var line in _output.Reader.ReadAllAsync(cancellationToken))
				await _connection.WriteLineAsync(line, cancellationToken);
		}
		catch (OperationCanceledException)
		{
			// Shutting down.
		}
	}

	private string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
