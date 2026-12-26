using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A trainable skill definition. Stored one-per-file under <c>Data/skills/</c>, with the
/// file named after the id (for example <c>melee.json</c>).
/// </summary>
public sealed class Skill
{
	/// <summary>The character level required to train a skill's final level.</summary>
	public const int HighestRequiredPlayerLevel = 40;

	/// <summary>Symbolic id such as <c>melee</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Display name, for example "Melee".</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Description shown when the skill is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// The player class this skill belongs to. Serialized as just its id; the loader resolves
	/// the stub to the real class.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass Class { get; set; } = new();

	/// <summary>
	/// The skill's levels, one per level of training. Level 1 is the first entry.
	/// </summary>
	public List<SkillLevel> Levels { get; set; } = new();

	/// <summary>
	/// The character level required to train <paramref name="skillLevel"/> (1-based). The
	/// first level is available at any character level, the last requires
	/// <see cref="HighestRequiredPlayerLevel"/>, and the intermediate levels are evenly
	/// distributed between them. For a skill belonging to the player's primary class the
	/// requirement is halved, rounded up.
	/// </summary>
	public int GetRequiredPlayerLevel(int skillLevel, PlayerClass? playerClass)
	{
		if (skillLevel < 1 || skillLevel > Levels.Count)
			throw new ArgumentOutOfRangeException(
				nameof(skillLevel),
				$"Skill level must be between 1 and {Levels.Count} but was {skillLevel}.");

		if (skillLevel == 1)
			return 1;

		var required = 1 + (HighestRequiredPlayerLevel - 1) * (skillLevel - 1) / (Levels.Count - 1);
		var isPrimaryClass = playerClass is not null
			&& !string.IsNullOrWhiteSpace(playerClass.Id)
			&& string.Equals(Class.Id, playerClass.Id, StringComparison.OrdinalIgnoreCase);

		return isPrimaryClass ? Math.Max(1, (required + 1) / 2) : required;
	}

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Skill id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Skill id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Skill '{Id}' must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Skill '{Id}' must have a description.");

		if (Class is null || string.IsNullOrWhiteSpace(Class.Id))
			throw new GameDataException($"Skill '{Id}' must belong to a player class.");

		if (Levels is null || Levels.Count == 0)
			throw new GameDataException($"Skill '{Id}' must have at least one level.");

		for (var i = 0; i < Levels.Count; i++)
		{
			var level = Levels[i];
			if (level is null)
				throw new GameDataException($"Skill '{Id}' level {i + 1} is null.");

			if (level.Modifiers is null)
				level.Modifiers = new();

			foreach (var (modifier, value) in level.Modifiers)
			{
				if (!Enum.IsDefined(modifier))
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} has an unknown modifier '{modifier}'.");

				if (value == 0)
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} modifier '{modifier}' must not be zero.");
			}

			if (level.Abilities is null)
				level.Abilities = new();

			foreach (var ability in level.Abilities.Keys)
			{
				if (ability is null || string.IsNullOrWhiteSpace(ability.Id))
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} has an ability with a blank id.");
			}
		}
	}
}
