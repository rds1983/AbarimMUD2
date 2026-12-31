using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A usable ability definition. Physical abilities live under
/// <c>Data/abilities/physical/</c> and spells under <c>Data/abilities/spells/</c>, one file
/// per ability named after its id (for example <c>potionOfHealing.json</c>).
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

	/// <summary>
	/// The player class this ability belongs to, if any. When set the ability is a "prime"
	/// ability and only that class may use it. Serialized as just the class id; the loader
	/// resolves the stub to the real class.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass? Class { get; set; }

	/// <summary>True when this ability is restricted to a single player class.</summary>
	[JsonIgnore]
	public bool IsPrime => Class is not null && !string.IsNullOrWhiteSpace(Class.Id);

	/// <summary>Ability message templates, all using the tokens described on
	/// <see cref="AbilityMessageTemplate"/>. Each event has a version shown to the user and one
	/// shown to everyone else in the room.</summary>
	public string? MissToUser { get; set; }

	public string? MissToRoom { get; set; }

	public string? HitToUser { get; set; }

	public string? HitToRoom { get; set; }

	/// <summary>Message shown when a temporary affect from this ability wears off.</summary>
	public string? DeactivatedToUser { get; set; }

	/// <summary>Message shown to everyone else in the destination room when a special ability
	/// moves the user there.</summary>
	public string? ArrivalToRoom { get; set; }

	public string? KillToUser { get; set; }

	public string? KillToRoom { get; set; }

	/// <summary>Hard-coded effect performed when the ability is used, if any.</summary>
	public SpecialAbility? Special { get; set; }

	/// <summary>Mana spent to use the ability.</summary>
	public int ManaCost { get; set; }

	/// <summary>Movement points spent to use the ability.</summary>
	public int MvCost { get; set; }

	/// <summary>
	/// How long the user's next commands are held after using this ability, in milliseconds.
	/// Held commands are queued and run in order once the lag ends.
	/// </summary>
	public int CommandLagInMs { get; set; }

	/// <summary>
	/// Modifiers this ability grants temporarily when used, with their duration.
	/// </summary>
	public AbilityAffects? Affects { get; set; }

	/// <summary>Immediate effects applied when the ability is used.</summary>
	public List<InstantEffect> InstantEffects { get; set; } = new();

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Ability id must not be empty.");

		if (!NameRules.IsValidIdentifier(Id))
			throw new GameDataException(
				$"Ability id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxIdentifierLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Ability '{Id}' must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Ability '{Id}' must have a description.");

		if (!Enum.IsDefined(Type))
			throw new GameDataException($"Ability '{Id}' has an unknown type '{Type}'.");

		if ((Flags & ~(AbilityFlags.Offensive | AbilityFlags.FightSkill
				| AbilityFlags.TargetFullHp | AbilityFlags.NotFighting
				| AbilityFlags.DependOnPower)) != 0)
			throw new GameDataException($"Ability '{Id}' has unknown flags '{Flags}'.");

		if (Class is not null && string.IsNullOrWhiteSpace(Class.Id))
			throw new GameDataException($"Ability '{Id}' has a blank class id.");

		if ((Flags & AbilityFlags.Offensive) != 0)
		{
			RequireMessage("missToUser", MissToUser);
			RequireMessage("missToRoom", MissToRoom);
			RequireMessage("hitToUser", HitToUser);
			RequireMessage("hitToRoom", HitToRoom);
			RequireMessage("killToUser", KillToUser);
			RequireMessage("killToRoom", KillToRoom);
		}

		if (Special is { } special)
		{
			if (!Enum.IsDefined(special))
				throw new GameDataException($"Ability '{Id}' has an unknown special '{special}'.");

			if (special == SpecialAbility.Recall)
			{
				RequireMessage("hitToUser", HitToUser);
				RequireMessage("hitToRoom", HitToRoom);
			}
		}

		if (ManaCost < 0)
			throw new GameDataException($"Ability '{Id}' mana cost must be non-negative.");

		if (MvCost < 0)
			throw new GameDataException($"Ability '{Id}' movement cost must be non-negative.");

		if (CommandLagInMs < 0)
			throw new GameDataException($"Ability '{Id}' command lag must be non-negative.");

		if (Affects is not null)
		{
			if (Affects.DurationInSeconds <= 0)
				throw new GameDataException(
					$"Ability '{Id}' affect duration must be positive but was {Affects.DurationInSeconds}.");

			if (Affects.Values is null)
				throw new GameDataException($"Ability '{Id}' must define an affects values object.");

			foreach (var (modifier, affect) in Affects.Values)
			{
				if (!Enum.IsDefined(modifier))
					throw new GameDataException(
						$"Ability '{Id}' has an unknown affect modifier '{modifier}'.");

				if (affect is null)
					throw new GameDataException(
						$"Ability '{Id}' has a null affect for '{modifier}'.");

				if (affect.Type != modifier)
					throw new GameDataException(
						$"Ability '{Id}' affect '{modifier}' names modifier '{affect.Type}'.");

				if (affect.Value == 0)
					throw new GameDataException(
						$"Ability '{Id}' affect '{modifier}' must not be zero.");
			}
		}

		if (InstantEffects is null)
			InstantEffects = new();

		foreach (var effect in InstantEffects)
		{
			if (effect is null)
				throw new GameDataException($"Ability '{Id}' has a null instant effect.");

			effect.Validate(Id);
		}
	}

	private void RequireMessage(string field, string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
			throw new GameDataException(
				$"Ability '{Id}' must define a non-empty '{field}' message.");
	}

}
