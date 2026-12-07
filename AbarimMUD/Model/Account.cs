using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Account
{
	public string Name { get; set; } = string.Empty;

	public string PasswordHash { get; set; } = string.Empty;

	/// <summary>When the account was registered, in UTC.</summary>
	public DateTime CreationDateTime { get; set; }

	/// <summary>When the account last logged in, in UTC. Null if never logged in.</summary>
	public DateTime? LastLoginDateTime { get; set; }

	public void SetPassword(string password) => PasswordHash = PasswordHasher.Hash(password);

	public bool VerifyPassword(string password) => PasswordHasher.Verify(password, PasswordHash);

	public void Validate()
	{
		Name = NameRules.Normalize(Name);
		if (!NameRules.IsValidAccountName(Name))
			throw new GameDataException(
				$"Account name '{Name}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits, starting with a letter.");

		if (!PasswordHasher.IsValid(PasswordHash))
			throw new GameDataException(
				$"Account '{Name}' has an invalid password hash.");
	}
}
