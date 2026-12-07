using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Services;

public static class AccountService
{
	private static readonly object RegistrationSync = new();

	public static Account Register(string name, string password)
	{
		if (!NameRules.IsValidAccountName(name))
			throw new GameActionException(
				$"Invalid account name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits, starting with a letter.");

		if (!PasswordRules.IsValid(password))
			throw new GameActionException(
				$"Invalid password. Use {PasswordRules.MinLength}-{PasswordRules.MaxLength} characters.");

		var trimmed = name.Trim();

		// Serialize the check-then-insert so two concurrent registrations cannot
		// both pass the existence check for the same name.
		lock (RegistrationSync)
		{
			if (GameContext.Game.TryGetAccount(trimmed, out _))
				throw new GameActionException($"Account '{trimmed}' already exists.");

			var account = new Account
			{
				Name = trimmed,
				CreationDateTime = DateTime.UtcNow,
			};
			account.SetPassword(password);

			GameContext.Game.AddAccount(account);
			GameContext.Store.SaveAccount(account);
			return account;
		}
	}

	public static Account Login(string name, string password)
	{
		if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(password))
			throw new GameActionException("Account name and password are required.");

		if (!GameContext.Game.TryGetAccount(name, out var account) || !account.VerifyPassword(password))
			throw new GameActionException("Invalid account name or password.");

		account.LastLoginDateTime = DateTime.UtcNow;
		GameContext.Store.SaveAccount(account);

		return account;
	}
}
