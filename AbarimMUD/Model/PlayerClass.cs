using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A player class definition (for example Warrior or Mage). Stored one-per-file under
/// <c>Data/playerclasses/</c>.
/// </summary>
public sealed class PlayerClass
{
	/// <summary>The least any starting attribute may be.</summary>
	public const int MinStartingAttribute = 100;

	/// <summary>Symbolic id such as <c>warrior</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Display name, for example "Warrior".</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Description shown when the class is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Hit points a new member of this class starts with.</summary>
	public int StartingHitpoints { get; set; }

	/// <summary>Mana a new member of this class starts with.</summary>
	public int StartingMana { get; set; }

	/// <summary>Movement points a new member of this class starts with.</summary>
	public int StartingMoves { get; set; }

	/// <summary>Skill points a new member of this class starts with.</summary>
	public int StartingSkillPoints { get; set; }

	/// <summary>Gold a new member of this class starts with.</summary>
	public long StartingGold { get; set; }

	/// <summary>Hit points gained per level.</summary>
	public int HitpointsPerLevel { get; set; }

	/// <summary>Mana gained per level.</summary>
	public int ManaPerLevel { get; set; }

	/// <summary>Movement points gained per level.</summary>
	public int MovesPerLevel { get; set; }

	/// <summary>
	/// Items a new member of this class starts wearing. Serialized as item ids; the loader
	/// resolves the stubs to real items, and a player receives them on entering the world.
	/// </summary>
	[JsonConverter(typeof(ItemRefListConverter))]
	public List<Item> StartingEquipment { get; set; } = new();

	/// <summary>
	/// Items a new member of this class starts carrying. Serialized as item ids; the loader
	/// resolves the stubs to real items, and a new player is seeded with them on creation.
	/// </summary>
	[JsonConverter(typeof(InventoryJsonConverter))]
	public Inventory StartingInventory { get; set; } = new();

	/// <summary>
	/// Skills a new member of this class starts trained in. Serialized as skill ids; the
	/// loader resolves the stubs, and a new player receives them at level 1.
	/// </summary>
	[JsonConverter(typeof(SkillRefListConverter))]
	public List<Skill> StartingSkills { get; set; } = new();

	/// <summary>
	/// Flat modifier bonuses every member of this class always has, on top of equipment and
	/// skills. Keyed by what they modify; zero values are not allowed.
	/// </summary>
	public Dictionary<ModifierType, int> PrimeModifiers { get; set; } = new();

	/// <summary>
	/// Abilities every member of this class always knows, each with a flat power bonus.
	/// Serialized as a map from ability id to power.
	/// </summary>
	[JsonConverter(typeof(AbilityPowerMapConverter))]
	public Dictionary<Ability, int> PrimeAbilities { get; set; } = new();

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Player class id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Player class id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Player class '{Id}' must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Player class '{Id}' must have a description.");

		if (StartingHitpoints < MinStartingAttribute)
			throw new GameDataException(
				$"Player class '{Id}' must start with at least {MinStartingAttribute} hitpoints.");

		if (StartingMana < MinStartingAttribute)
			throw new GameDataException(
				$"Player class '{Id}' starting mana must be at least {MinStartingAttribute}.");

		if (StartingMoves < MinStartingAttribute)
			throw new GameDataException(
				$"Player class '{Id}' starting moves must be at least {MinStartingAttribute}.");

		if (StartingSkillPoints < 0)
			throw new GameDataException(
				$"Player class '{Id}' starting skill points must be non-negative.");

		if (StartingGold < 0)
			throw new GameDataException(
				$"Player class '{Id}' starting gold must be non-negative.");

		if (HitpointsPerLevel < 0)
			throw new GameDataException($"Player class '{Id}' hitpoints per level must be non-negative.");

		if (ManaPerLevel < 0)
			throw new GameDataException($"Player class '{Id}' mana per level must be non-negative.");

		if (MovesPerLevel < 0)
			throw new GameDataException($"Player class '{Id}' moves per level must be non-negative.");

		if (StartingEquipment is null)
			StartingEquipment = new();

		var equippedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in StartingEquipment)
		{
			if (item is null || string.IsNullOrWhiteSpace(item.Id))
				throw new GameDataException(
					$"Player class '{Id}' has a blank starting equipment id.");

			if (!equippedIds.Add(item.Id))
				throw new GameDataException(
					$"Player class '{Id}' lists item '{item.Id}' in its starting equipment more than once.");
		}

		if (StartingInventory is null)
			StartingInventory = new();

		foreach (var entry in StartingInventory.Entries)
		{
			if (string.IsNullOrWhiteSpace(entry.Item.Definition.Id))
				throw new GameDataException(
					$"Player class '{Id}' has a blank starting inventory id.");
		}

		if (StartingSkills is null)
			StartingSkills = new();

		var skillIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var skill in StartingSkills)
		{
			if (skill is null || string.IsNullOrWhiteSpace(skill.Id))
				throw new GameDataException(
					$"Player class '{Id}' has a blank starting skill id.");

			if (!skillIds.Add(skill.Id))
				throw new GameDataException(
					$"Player class '{Id}' lists skill '{skill.Id}' in its starting skills more than once.");
		}

		if (PrimeModifiers is null)
			PrimeModifiers = new();

		foreach (var (modifier, value) in PrimeModifiers)
		{
			if (!Enum.IsDefined(modifier))
				throw new GameDataException(
					$"Player class '{Id}' has an unknown prime modifier '{modifier}'.");

			if (value == 0)
				throw new GameDataException(
					$"Player class '{Id}' prime modifier '{modifier}' must not be zero.");
		}

		if (PrimeAbilities is null)
			PrimeAbilities = new();

		foreach (var (ability, power) in PrimeAbilities)
		{
			if (ability is null || string.IsNullOrWhiteSpace(ability.Id))
				throw new GameDataException(
					$"Player class '{Id}' has a blank prime ability id.");

			if (power == 0)
				throw new GameDataException(
					$"Player class '{Id}' prime ability '{ability.Id}' must not be zero.");
		}
	}
}
