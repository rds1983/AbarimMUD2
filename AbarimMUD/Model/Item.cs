using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// An item definition (weapon, armour, potion, scroll...). Stored one-per-file under
/// <c>Data/items/</c>, with the file named after the id (for example
/// <c>novicePotionOfHealing.json</c>).
/// </summary>
public sealed class Item
{
	/// <summary>Symbolic id such as <c>shortSword</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>
	/// Name shown to players, for example "a short sword". May begin with an article.
	/// </summary>
	public string ShortName { get; set; } = string.Empty;

	/// <summary>Description shown when the item is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Words a player can use to refer to the item.</summary>
	public List<string> Keywords { get; set; } = new();

	/// <summary>What the item is and where it is worn or how it is used.</summary>
	public ItemType Type { get; set; }

	/// <summary>Special properties of the item, such as being usable for a stab.</summary>
	public ItemFlags Flags { get; set; }

	/// <summary>
	/// The kind of attack a weapon makes. Only meaningful for
	/// <see cref="ItemType.EquipmentWeapon"/>; ignored otherwise.
	/// </summary>
	public AttackType? AttackType { get; set; }

	/// <summary>
	/// The damage range of a weapon, written as a compact "min-max" string (for example
	/// <c>"3-7"</c>). Only meaningful for <see cref="ItemType.EquipmentWeapon"/>.
	/// </summary>
	[JsonConverter(typeof(ValueRangeJsonConverter))]
	public ValueRange? DamageRange { get; set; }

	/// <summary>
	/// The item's base value in gold. Shops buy at this price and sell for a share of it.
	/// Defaults to 100; must be non-negative.
	/// </summary>
	public int Price { get; set; } = 100;

	/// <summary>
	/// Material the item is made from (for example <c>iron</c> or <c>leather</c>). Some
	/// enchantments only apply to particular materials when worn equipment sets it.
	/// </summary>
	public string? Material { get; set; }

	/// <summary>
	/// Enchantment tier from 1 to 5, or <c>null</c> when the item cannot be enchanted.
	/// The tier selects which kind of enchantment stones are consumed.
	/// </summary>
	public int? EnchantmentTier { get; set; }

	/// <summary>
	/// Flat bonuses this item grants while worn, keyed by the value they modify. Only
	/// meaningful for equipment; non-equipment items must leave it empty.
	/// </summary>
	public Dictionary<ModifierType, int> WornAffects { get; set; } = new();

	/// <summary>
	/// The ability this item invokes when used, if any. Serialized as
	/// <c>"abilityId:power"</c>; the ability stub is resolved by <see cref="Game"/>.
	/// </summary>
	[JsonConverter(typeof(AbilityPowerRefConverter))]
	public AbilityPower? Ability { get; set; }

	/// <summary>
	/// Items consumed when a shopkeeper crafts this item. Item ids are resolved to real
	/// definitions by <see cref="Game"/>.
	/// </summary>
	[JsonConverter(typeof(InventoryJsonConverter))]
	public Inventory CraftingComponents { get; set; } = new();

	/// <summary>Gold charged by a shopkeeper to craft this item; at least 0.</summary>
	public int CraftingPrice { get; set; }

	/// <summary>
	/// True when <paramref name="keyword"/> is the start of one of this item's keywords,
	/// ignoring case (so "sw" and "short" both match "shortsword").
	/// </summary>
	public bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Keywords is not null
		&& Keywords.Any(k => k.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Item id must not be empty.");

		if (!NameRules.IsValidIdentifier(Id))
			throw new GameDataException(
				$"Item id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxIdentifierLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(ShortName))
			throw new GameDataException($"Item '{Id}' must have a short name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Item '{Id}' must have a description.");

		if (Keywords is null || Keywords.Count == 0)
			throw new GameDataException($"Item '{Id}' must have at least one keyword.");

		foreach (var keyword in Keywords)
		{
			if (string.IsNullOrWhiteSpace(keyword))
				throw new GameDataException($"Item '{Id}' has a blank keyword.");
		}

		if (!Enum.IsDefined(this.Type))
			throw new GameDataException($"Item '{Id}' has an unknown type '{this.Type}'.");

		if (Price < 0)
			throw new GameDataException($"Item '{Id}' price must be non-negative but was {Price}.");

		if (Material is not null)
		{
			Material = Material.Trim();
			if (Material.Length == 0)
				throw new GameDataException($"Item '{Id}' material must not be blank.");

			if (!Type.IsEquipment())
				throw new GameDataException(
					$"Item '{Id}' has a material but is not equipment.");
		}

		if (EnchantmentTier is { } enchantmentTier)
		{
			if (enchantmentTier is < 1 or > 5)
				throw new GameDataException(
					$"Item '{Id}' enchantment tier must be between 1 and 5 but was {enchantmentTier}.");

			if (!Type.IsEquipment())
				throw new GameDataException(
					$"Item '{Id}' has an enchantment tier but is not equipment.");
		}

		var isWeapon = Type == ItemType.EquipmentWeapon;

		if ((Flags & ~ItemFlags.Stab) != 0)
			throw new GameDataException($"Item '{Id}' has unknown flags '{Flags}'.");

		if ((Flags & ItemFlags.Stab) != 0 && !isWeapon)
			throw new GameDataException(
				$"Item '{Id}' has the stab flag but is not a weapon.");

		if (isWeapon)
		{
			if (AttackType is null)
				throw new GameDataException(
					$"Weapon '{Id}' must have an attack type.");

			if (!Enum.IsDefined(AttackType.Value))
				throw new GameDataException(
					$"Item '{Id}' has an unknown attack type '{AttackType}'.");

			if (DamageRange is null)
				throw new GameDataException(
					$"Weapon '{Id}' must have a damage range.");

			if (!DamageRange.Value.IsValid)
				throw new GameDataException(
					$"Item '{Id}' damage range must have 0 <= min <= max but was {DamageRange.Value}.");
		}
		else
		{
			if (AttackType is not null)
				throw new GameDataException(
					$"Item '{Id}' has an attack type but is not a weapon.");

			if (DamageRange is not null)
				throw new GameDataException(
					$"Item '{Id}' has a damage range but is not a weapon.");
		}

		if (CraftingComponents is null)
			CraftingComponents = new();

		foreach (var entry in CraftingComponents.Entries)
		{
			if (string.IsNullOrWhiteSpace(entry.Item.Definition.Id))
				throw new GameDataException(
					$"Item '{Id}' has a blank crafting component item id.");
		}

		if (CraftingPrice < 0)
			throw new GameDataException(
				$"Item '{Id}' crafting price must be non-negative but was {CraftingPrice}.");

		if (WornAffects is null)
			WornAffects = new();

		if (Ability is not null)
		{
			if (Ability.Ability is null || string.IsNullOrWhiteSpace(Ability.Ability.Id))
				throw new GameDataException($"Item '{Id}' has an ability without an id.");

			if (Ability.Power < 0)
				throw new GameDataException(
					$"Item '{Id}' ability power must be non-negative but was {Ability.Power}.");
		}

		foreach (var (modifier, value) in WornAffects)
		{
			if (!Enum.IsDefined(modifier))
				throw new GameDataException(
					$"Item '{Id}' has an unknown worn affect '{modifier}'.");

			if (!Type.IsEquipment())
				throw new GameDataException(
					$"Item '{Id}' has worn affects but is not equipment.");

			if (value == 0)
				throw new GameDataException(
					$"Item '{Id}' worn affect '{modifier}' must not be zero.");
		}
	}
}
