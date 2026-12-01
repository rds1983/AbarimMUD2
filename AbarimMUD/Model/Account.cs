using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Account
{
    public string Name { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public void SetPassword(string password) => PasswordHash = PasswordHasher.Hash(password);

    public bool VerifyPassword(string password) => PasswordHasher.Verify(password, PasswordHash);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new GameDataException("Account name must not be empty.");

        if (!PasswordHasher.IsValid(PasswordHash))
            throw new GameDataException(
                $"Account '{Name}' has an invalid password hash.");
    }
}
