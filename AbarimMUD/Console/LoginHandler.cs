using AbarimMUD.Model;
using AbarimMUD.Services;

namespace AbarimMUD.Console;

/// <summary>
/// Welcome, login and registration. On success it switches the session to
/// <see cref="MainMenuHandler"/>.
/// </summary>
public sealed class LoginHandler : Handler
{
	private enum Mode
	{
		Welcome,
		LoginAccount,
		LoginPassword,
		RegisterAccount,
		RegisterPassword,
		RegisterPasswordConfirmation,
	}

	private Mode _mode = Mode.Welcome;
	private string? _pendingName;
	private string? _pendingPassword;

	public LoginHandler(GameSession session)
		: base(session)
	{
	}

	public override void OnSet() => ShowWelcomeMenu();

	public override void Process(string input)
	{
		switch (_mode)
		{
			case Mode.Welcome:
				ProcessWelcome(input);
				break;
			case Mode.LoginAccount:
				ProcessLoginAccount(input);
				break;
			case Mode.LoginPassword:
				ProcessLoginPassword(input);
				break;
			case Mode.RegisterAccount:
				ProcessRegisterAccount(input);
				break;
			case Mode.RegisterPassword:
				ProcessRegisterPassword(input);
				break;
			case Mode.RegisterPasswordConfirmation:
				ProcessRegisterPasswordConfirmation(input);
				break;
		}
	}

	private void ShowWelcomeMenu()
	{
		_mode = Mode.Welcome;
		SendLine();
		SendLine(Color("== AbarimMUD ==", Ansi.BoldCyan));
		SendLine("1) Log in");
		SendLine("2) Register");
		SendLine("q) Quit");
		Send("> ");
	}

	private void ProcessWelcome(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "":
				Send("> ");
				break;
			case "q" or "quit" or "exit":
				SendLine("Goodbye.");
				Session.End();
				break;
			case "1" or "login" or "l":
				_mode = Mode.LoginAccount;
				Send("Account name (blank to cancel): ");
				break;
			case "2" or "register" or "r":
				_mode = Mode.RegisterAccount;
				Send("Account name (blank to cancel): ");
				break;
			default:
				SendLine(Color("Unknown command.", Ansi.Red));
				Send("> ");
				break;
		}
	}

	private void ProcessLoginAccount(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			ShowWelcomeMenu();
			return;
		}

		_pendingName = name.Trim();
		_mode = Mode.LoginPassword;
		Send("Password: ");
	}

	private void ProcessLoginPassword(string password)
	{
		try
		{
			var account = AccountService.Login(_pendingName!, password);
			Session.Logger.Info("Account '{Account}' logged in.", account.Name);
			SendLine(Color($"Welcome back, {account.Name}.", Ansi.Green));
			EnterMainMenu(account);
		}
		catch (GameActionException ex)
		{
			SendLine(Color(ex.Message, Ansi.Red));
			ShowWelcomeMenu();
		}
	}

	private void ProcessRegisterAccount(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			ShowWelcomeMenu();
			return;
		}

		_pendingName = name.Trim();
		_mode = Mode.RegisterPassword;
		Send("Password: ");
	}

	private void ProcessRegisterPassword(string password)
	{
		_pendingPassword = password;
		_mode = Mode.RegisterPasswordConfirmation;
		Send("Confirm password: ");
	}

	private void ProcessRegisterPasswordConfirmation(string confirmation)
	{
		if (confirmation != _pendingPassword)
		{
			_pendingName = null;
			_pendingPassword = null;
			SendLine(Color("Passwords do not match. Registration cancelled.", Ansi.Red));
			ShowWelcomeMenu();
			return;
		}

		try
		{
			var account = AccountService.Register(_pendingName!, _pendingPassword!);
			Session.Logger.Info("Account '{Account}' registered.", account.Name);
			SendLine(Color($"Account '{account.Name}' created.", Ansi.Green));
			EnterMainMenu(account);
		}
		catch (GameActionException ex)
		{
			SendLine(Color(ex.Message, Ansi.Red));
			ShowWelcomeMenu();
		}
	}

	private void EnterMainMenu(Account account)
	{
		Session.Account = account;
		Session.CurrentHandler = new MainMenuHandler(Session);
	}
}
