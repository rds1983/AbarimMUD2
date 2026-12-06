using System.Text.Json.Serialization;
using AbarimMUD.Console;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Player
{
	public string Name { get; set; } = string.Empty;

	/// <summary>Optional description shown when another player examines this one.</summary>
	public string? Description { get; set; }

	/// <summary>The player's sex.</summary>
	public Sex Sex { get; set; } = Sex.Male;

	/// <summary>Player level, at least 1.</summary>
	public int Level { get; set; } = 1;

	/// <summary>When the player was created, in UTC.</summary>
	public DateTime CreationDateTime { get; set; }

	/// <summary>When the player last entered the game, in UTC. Null if never played.</summary>
	public DateTime? LastLoginDateTime { get; set; }

	/// <summary>
	/// The player's class. Serialized as just its id; the loader resolves the stub to the
	/// real class and rejects players whose class is missing or unknown.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass Class { get; set; } = new();

	[JsonIgnore]
	public Account Account { get; set; } = new();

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

		if (Name.Length == 0)
			throw new GameDataException("Player name must not be empty.");

		if (string.IsNullOrWhiteSpace(Account.Name))
			throw new GameDataException($"Player '{Name}' must link to an account.");

		if (!Enum.IsDefined(this.Role))
			throw new GameDataException($"Player '{Name}' has an unknown role '{this.Role}'.");

		if (!Enum.IsDefined(this.Sex))
			throw new GameDataException($"Player '{Name}' has an unknown sex '{this.Sex}'.");

		if (Level < 1)
			throw new GameDataException($"Player '{Name}' must have a level of at least 1.");
	}
}
