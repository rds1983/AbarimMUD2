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
		ConfirmReconnect,
	}

	private Mode _mode = Mode.Top;
	private Player? _pendingReconnect;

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
		try
		{
			var player = PlayerService.CreatePlayer(Session.Account!, name);
			SendLine(Color($"Player '{player.Name}' created with role {player.Role}.", Ansi.Green));
		}
		catch (GameActionException ex)
		{
			SendLine(Color(ex.Message, Ansi.Red));
		}

		ShowMainMenu();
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
			var inGame = GameContext.Sessions.IsInGame(players[i])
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
			&& string.Equals(byName.AccountName, Session.Account!.Name, StringComparison.OrdinalIgnoreCase))
			selected = byName;

		if (selected is null)
		{
			SendLine(Color("No such player.", Ansi.Red));
			ShowPlayerList();
			return;
		}

		// If the player is already in the game, ask before taking over their session.
		if (GameContext.Sessions.IsInGame(selected))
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

				var existing = GameContext.Sessions.FindSession(player);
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
