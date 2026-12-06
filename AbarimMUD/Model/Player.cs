using System.Text.Json.Serialization;
using AbarimMUD.Console;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Player
{
	public string Name { get; set; } = string.Empty;

	/// <summary>Optional description shown when another player examines this one.</summary>
	public string? Description { get; set; }

	[JsonIgnore]
	public string AccountName { get; set; } = string.Empty;

	/// <summary>
	/// The session controlling this player while they are in the game, or <c>null</c> when
	/// they are offline.
	/// </summary>
	[JsonIgnore]
	public GameSession? Session { get; set; }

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
