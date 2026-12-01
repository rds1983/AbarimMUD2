using System.Text.RegularExpressions;
using AbarimMUD.Model;
using AbarimMUD.Networking;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Console;

public sealed class GameSession
{
	private static readonly Regex AnsiPattern =
		new("\u001b\\[[0-9;]*m", RegexOptions.Compiled);

	private readonly Game _game;
	private readonly AccountService _accounts;
	private readonly PlayerService _players;
	private readonly IClientConnection _connection;
	private readonly string _dataDirectory;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();

	private PlayerLog? _activeLog;

	public GameSession(
		Game game,
		AccountService accounts,
		PlayerService players,
		IClientConnection connection,
		string dataDirectory)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
		_players = players ?? throw new ArgumentNullException(nameof(players));
		_connection = connection ?? throw new ArgumentNullException(nameof(connection));
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		_dataDirectory = dataDirectory;
	}

	public async Task RunAsync(CancellationToken cancellationToken = default)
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
			var account = _accounts.Register(name, password);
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
			var account = _accounts.Login(name, password);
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
			var player = _players.CreatePlayer(account, name);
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
		var players = _players.GetPlayers(account);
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
		else if (!_game.TryGetPlayer(selection, out selected)
				 || !string.Equals(selected.AccountName, account.Name, StringComparison.OrdinalIgnoreCase))
		{
			await WriteAsync(Color("No such player.", Ansi.Red), cancellationToken);
			return;
		}

		_logger.Info("Player '{Player}' started by account '{Account}'.", selected.Name, account.Name);
		await PlayGameAsync(selected, cancellationToken);
	}

	private async Task PlayGameAsync(
		Player player,
		CancellationToken cancellationToken,
		bool returnToMenu = true)
	{
		_activeLog = new PlayerLog(_dataDirectory, player.AccountName, player.Name);
		_activeLog.WriteOutput($"=== {player.Name} entered the game ===");

		try
		{
			var room = _game.GetStartingRoom();
			await ShowRoomAsync(room, cancellationToken);

			while (true)
			{
				var command = await ReadCommandAsync(cancellationToken);
				if (command is null)
					return;

				if (command.Length == 0)
					continue;

				if (command is "q" or "quit" or "logout")
				{
					await WriteAsync(
						returnToMenu ? "You return to the main menu." : "Goodbye.",
						cancellationToken);
					return;
				}

				if (!DirectionParser.TryParse(command, out var direction))
				{
					await WriteAsync(
						Color(
							"Unknown command. Try a direction (north, south, east, west, up, down) or 'quit'.",
							Ansi.Red),
						cancellationToken);
					continue;
				}

				try
				{
					room = Movement.Move(_game.World, room, direction);
					await ShowRoomAsync(room, cancellationToken);
				}
				catch (GameActionException ex)
				{
					await WriteAsync(Color(ex.Message, Ansi.Red), cancellationToken);
				}
			}
		}
		finally
		{
			_activeLog.WriteOutput($"=== {player.Name} left the game ===");
			_activeLog.Dispose();
			_activeLog = null;
		}
	}

	private async Task ShowRoomAsync(Room room, CancellationToken cancellationToken)
	{
		await WriteAsync("", cancellationToken);
		await WriteAsync(Color(room.Name, Ansi.BoldCyan), cancellationToken);
		await WriteAsync("", cancellationToken);
		await WriteAsync(room.Description, cancellationToken);
		await WriteAsync("", cancellationToken);

		var exitNames = room.Exits.Keys
			.OrderBy(d => d)
			.Select(d => d.ToString().ToLowerInvariant())
			.ToList();

		await WriteAsync(
			exitNames.Count == 0
				? Color("Exits: none.", Ansi.Gray)
				: Color($"Exits: {string.Join(", ", exitNames)}.", Ansi.BoldGreen),
			cancellationToken);

		await WriteAsync("", cancellationToken);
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

	private Task WriteAsync(string text, CancellationToken cancellationToken)
	{
		_activeLog?.WriteOutput(StripAnsi(text));
		return _connection.WriteLineAsync(text, cancellationToken);
	}

	private string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;

	private static string StripAnsi(string text) =>
		AnsiPattern.Replace(text, string.Empty);
}
