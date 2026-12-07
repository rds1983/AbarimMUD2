using AbarimMUD.Model;
using AbarimMUD.Services;

namespace AbarimMUD.Console;

/// <summary>
/// Chooses or creates a player for the logged-in account, or logs out.
/// </summary>
public sealed class MainMenuHandler : Handler
{
	private enum Mode
	{
		Top,
		SelectPlayer,
		CreatePlayer,
		CreateSex,
		CreateClass,
		ConfirmCreate,
		ConfirmReconnect,
	}

	private Mode _mode = Mode.Top;
	private Player? _pendingReconnect;
	private string? _pendingName;
	private Sex _pendingSex;
	private PlayerClass? _pendingClass;

	public MainMenuHandler(GameSession session)
		: base(session)
	{
	}

	public override void OnSet() => ShowMainMenu();

	public override void Process(string input)
	{
		switch (_mode)
		{
			case Mode.Top:
				ProcessMainMenu(input);
				break;
			case Mode.SelectPlayer:
				ProcessSelectPlayer(input);
				break;
			case Mode.CreatePlayer:
				ProcessCreatePlayer(input);
				break;
			case Mode.CreateSex:
				ProcessCreateSex(input);
				break;
			case Mode.CreateClass:
				ProcessCreateClass(input);
				break;
			case Mode.ConfirmCreate:
				ProcessConfirmCreate(input);
				break;
			case Mode.ConfirmReconnect:
				ProcessConfirmReconnect(input);
				break;
		}
	}

	private void ShowMainMenu()
	{
		_mode = Mode.Top;
		SendLine();
		SendLine(Color($"== Main menu ({Session.Account!.Name}) ==", Ansi.BoldCyan));
		SendLine("1) Play an existing player");
		SendLine("2) Create a new player");
		SendLine("q) Log out");
		Send("> ");
	}

	private void ProcessMainMenu(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "":
				Send("> ");
				break;
			case "q" or "quit" or "logout":
				SendLine("Logged out.");
				Session.Account = null;
				Session.CurrentHandler = new LoginHandler(Session);
				break;
			case "1" or "play":
				ShowPlayerList();
				break;
			case "2" or "create":
				_mode = Mode.CreatePlayer;
				Send("New player name: ");
				break;
			default:
				SendLine(Color("Unknown command.", Ansi.Red));
				Send("> ");
				break;
		}
	}

	private void ProcessCreatePlayer(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			ShowMainMenu();
			return;
		}

		var trimmed = name.Trim();
		if (!NameRules.IsValid(trimmed))
		{
			SendLine(Color(
				$"Invalid player name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.",
				Ansi.Red));
			Send("New player name: ");
			return;
		}

		if (GameContext.Game.TryGetPlayer(trimmed, out _))
		{
			SendLine(Color($"A player named '{trimmed}' already exists.", Ansi.Red));
			Send("New player name: ");
			return;
		}

		_pendingName = trimmed;
		_mode = Mode.CreateSex;
		Send("Sex (m/f): ");
	}

	private void ProcessCreateSex(string input)
	{
		if (!SexParser.TryParse(input, out var sex))
		{
			Send(Color("Please enter m or f: ", Ansi.Red));
			return;
		}

		_pendingSex = sex;

		var classes = GameContext.Game.PlayerClasses.Values
			.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
		if (classes.Count == 0)
		{
			SendLine(Color("No player classes are defined; cannot create a player.", Ansi.Red));
			ShowMainMenu();
			return;
		}

		_mode = Mode.CreateClass;
		SendLine("Choose a class:");
		for (var i = 0; i < classes.Count; i++)
			SendLine($"  {i + 1}) {Color(classes[i].Name, Ansi.BoldYellow)} - {classes[i].Description}");
		Send("Class: ");
	}

	private void ProcessCreateClass(string input)
	{
		var classes = GameContext.Game.PlayerClasses.Values
			.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

		PlayerClass? selected = null;
		if (int.TryParse(input, out var index) && index >= 1 && index <= classes.Count)
			selected = classes[index - 1];
		else if (!string.IsNullOrWhiteSpace(input))
			selected = classes.FirstOrDefault(c =>
				string.Equals(c.Id, input.Trim(), StringComparison.OrdinalIgnoreCase));

		if (selected is null)
		{
			Send(Color("No such class. Enter a number or class id: ", Ansi.Red));
			return;
		}

		_pendingClass = selected;
		_mode = Mode.ConfirmCreate;
		SendLine("Create this player?");
		SendLine($"  Name: {Color(_pendingName!, Ansi.BoldYellow)}");
		SendLine($"  Sex: {_pendingSex.ToString().ToLowerInvariant()}");
		SendLine($"  Class: {Color(selected.Name, Ansi.BoldYellow)} - {selected.Description}");
		if (GameContext.Game.Players.Count == 0)
			SendLine(Color("This is the first player in the game; it will be given the Owner role.", Ansi.Yellow));
		Send("Confirm (y/n): ");
	}

	private void ProcessConfirmCreate(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "y" or "yes":
				try
				{
					var player = PlayerService.CreatePlayer(
						Session.Account!, _pendingName!, _pendingClass!, _pendingSex);
					SendLine(Color(
						$"Player '{player.Name}' created: {_pendingClass!.Name}, {player.Sex.ToString().ToLowerInvariant()}, role {player.Role}.",
						Ansi.Green));
					if (player.Role == Role.Owner)
						SendLine(Color(
							$"'{player.Name}' is the first player, so it is now the Owner of the game.",
							Ansi.Yellow));
				}
				catch (GameActionException ex)
				{
					SendLine(Color(ex.Message, Ansi.Red));
				}

				_pendingName = null;
				_pendingClass = null;
				ShowMainMenu();
				break;
			case "n" or "no" or "":
				SendLine("Player creation cancelled.");
				_pendingName = null;
				_pendingClass = null;
				ShowMainMenu();
				break;
			default:
				Send(Color("Please answer y or n: ", Ansi.Red));
				break;
		}
	}

	private void ShowPlayerList()
	{
		var players = PlayerService.GetPlayers(Session.Account!);
		if (players.Count == 0)
		{
			SendLine("You have no players yet. Create one first.");
			ShowMainMenu();
			return;
		}

		_mode = Mode.SelectPlayer;
		SendLine("Your players:");
		for (var i = 0; i < players.Count; i++)
		{
			var inGame = GameContext.Game.FindPlayerInstance(players[i]) is not null
				? Color(" (in game)", Ansi.Yellow)
				: string.Empty;
			SendLine($"  {i + 1}) {Color(players[i].Name, Ansi.BoldYellow)} ({players[i].Role}){inGame}");
		}

		Send("Choose a player (blank to go back): ");
	}

	private void ProcessSelectPlayer(string selection)
	{
		if (string.IsNullOrWhiteSpace(selection))
		{
			ShowMainMenu();
			return;
		}

		var players = PlayerService.GetPlayers(Session.Account!);
		Player? selected = null;

		if (int.TryParse(selection, out var index) && index >= 1 && index <= players.Count)
			selected = players[index - 1];
		else if (GameContext.Game.TryGetPlayer(selection, out var byName)
			&& string.Equals(byName.Account.Name, Session.Account!.Name, StringComparison.OrdinalIgnoreCase))
			selected = byName;

		if (selected is null)
		{
			SendLine(Color("No such player.", Ansi.Red));
			ShowPlayerList();
			return;
		}

		// If the player is already in the game (including link-dead, with no live session),
		// ask before taking over.
		if (GameContext.Game.FindPlayerInstance(selected) is not null)
		{
			_pendingReconnect = selected;
			_mode = Mode.ConfirmReconnect;
			SendLine(Color(
				$"{selected.Name} is already in the game.",
				Ansi.Yellow));
			Send("Reconnect and disconnect the existing session? (y/n): ");
			return;
		}

		EnterWorld(selected);
	}

	private void ProcessConfirmReconnect(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "y" or "yes":
				var player = _pendingReconnect!;
				_pendingReconnect = null;

				var existing = player.Session;
				if (existing is not null)
				{
					Session.Logger.Info(
						"Player '{Player}' reconnected; disconnecting the previous session.",
						player.Name);
					existing.Kick("Your connection was replaced by a new login.");
				}

				EnterWorld(player);
				break;
			case "n" or "no" or "":
				_pendingReconnect = null;
				ShowMainMenu();
				break;
			default:
				Send(Color("Please answer y or n: ", Ansi.Red));
				break;
		}
	}

	private void EnterWorld(Player player)
	{
		Session.Logger.Info(
			"Player '{Player}' started by account '{Account}'.",
			player.Name,
			Session.Account!.Name);
		Session.EnterGameplay(player, returnToMenu: true);
	}
}
