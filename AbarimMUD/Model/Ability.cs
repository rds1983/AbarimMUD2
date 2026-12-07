using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A usable ability definition. Physical abilities live under
/// <c>Data/Abilities/Physical/</c> and spells under <c>Data/Abilities/Spells/</c>, one file
/// per ability named after its id (for example <c>kick.json</c>).
/// </summary>
public sealed class Ability
{
	/// <summary>Symbolic id such as <c>kick</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Display name, for example "Kick".</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Description shown when the ability is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Whether this is a physical technique or a spell.</summary>
	public AbilityType Type { get; set; }

	/// <summary>Flags describing what the ability does.</summary>
	public AbilityFlags Flags { get; set; }

	/// <summary>Ability-specific combat messages, all using the template tokens described on
	/// <see cref="AbilityMessageTemplate"/>. Each event has a version shown to the user and one
	/// shown to everyone else in the room.</summary>
	public string? MissToUser { get; set; }

	public string? MissToRoom { get; set; }

	public string? HitToUser { get; set; }

	public string? HitToRoom { get; set; }

	public string? KillToUser { get; set; }

	public string? KillToRoom { get; set; }

	/// <summary>Mana spent to use the ability.</summary>
	public int ManaCost { get; set; }

	/// <summary>Movement points spent to use the ability.</summary>
	public int MvCost { get; set; }

	/// <summary>
	/// How long the user's next commands are held after using this ability, in milliseconds.
	/// Held commands are queued and run in order once the lag ends.
	/// </summary>
	public int CommandLagInMs { get; set; }

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Ability id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Ability id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Ability '{Id}' must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Ability '{Id}' must have a description.");

		if (!Enum.IsDefined(Type))
			throw new GameDataException($"Ability '{Id}' has an unknown type '{Type}'.");

		if ((Flags & ~(AbilityFlags.Offensive | AbilityFlags.FightSkill
				| AbilityFlags.TargetFullHp | AbilityFlags.NotFighting)) != 0)
			throw new GameDataException($"Ability '{Id}' has unknown flags '{Flags}'.");

		if ((Flags & AbilityFlags.Offensive) != 0)
		{
			RequireMessage("missToUser", MissToUser);
			RequireMessage("missToRoom", MissToRoom);
			RequireMessage("hitToUser", HitToUser);
			RequireMessage("hitToRoom", HitToRoom);
			RequireMessage("killToUser", KillToUser);
			RequireMessage("killToRoom", KillToRoom);
		}

		if (ManaCost < 0)
			throw new GameDataException($"Ability '{Id}' mana cost must be non-negative.");

		if (MvCost < 0)
			throw new GameDataException($"Ability '{Id}' movement cost must be non-negative.");

		if (CommandLagInMs < 0)
			throw new GameDataException($"Ability '{Id}' command lag must be non-negative.");
	}

	private void RequireMessage(string field, string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
			throw new GameDataException(
				$"Offensive ability '{Id}' must define a non-empty '{field}' message.");
	}
}
