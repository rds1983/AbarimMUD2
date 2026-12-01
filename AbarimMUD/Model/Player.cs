using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Player
{
	public string Name { get; set; } = string.Empty;

	[JsonIgnore]
	public string AccountName { get; set; } = string.Empty;

	public Role Role { get; set; } = Role.Player;

	public void Validate()
	{
		Name = NameRules.Normalize(Name);
		AccountName = NameRules.Normalize(AccountName);

		if (Name.Length == 0)
			throw new GameDataException("Player name must not be empty.");

		if (AccountName.Length == 0)
			throw new GameDataException($"Player '{Name}' must link to an account.");

		if (!Enum.IsDefined(this.Role))
			throw new GameDataException($"Player '{Name}' has an unknown role '{this.Role}'.");
	}
}
