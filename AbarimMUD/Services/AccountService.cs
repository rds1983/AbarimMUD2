using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Services;

public sealed class AccountService
{
	private static readonly object RegistrationSync = new();

	private readonly Game _game;
	private readonly GameStore _store;

	public AccountService(Game game, GameStore store)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_store = store ?? throw new ArgumentNullException(nameof(store));
	}

	public Account Register(string name, string password)
	{
		if (!NameRules.IsValid(name))
			throw new GameActionException(
				$"Invalid account name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (!PasswordRules.IsValid(password))
			throw new GameActionException(
				$"Invalid password. Use {PasswordRules.MinLength}-{PasswordRules.MaxLength} characters.");

		var trimmed = name.Trim();

		// Serialize the check-then-insert so two concurrent registrations cannot
		// both pass the existence check for the same name.
		lock (RegistrationSync)
		{
			if (_game.TryGetAccount(trimmed, out _))
				throw new GameActionException($"Account '{trimmed}' already exists.");

			var account = new Account { Name = trimmed };
			account.SetPassword(password);

			_game.AddAccount(account);
			_store.SaveAccount(account);
			return account;
		}
	}

	public Account Login(string name, string password)
	{
		if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(password))
			throw new GameActionException("Account name and password are required.");

		if (!_game.TryGetAccount(name, out var account) || !account.VerifyPassword(password))
			throw new GameActionException("Invalid account name or password.");

		return account;
	}
}
