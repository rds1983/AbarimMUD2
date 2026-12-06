namespace AbarimMUD.Model;

/// <summary>
/// Everything a creature is wearing or wielding. Each equipment item type has its own
/// slot; a slot holds the <see cref="ItemInstance"/> worn there, or <c>null</c> when empty.
/// </summary>
public sealed class Equipment
{
	private readonly Dictionary<ItemType, ItemInstance> _slots = new();

	/// <summary>The item worn in each occupied slot.</summary>
	public IReadOnlyDictionary<ItemType, ItemInstance> Slots => _slots;

	/// <summary>Returns the item in <paramref name="slot"/>, or <c>null</c> when empty.</summary>
	public ItemInstance? Get(ItemType slot)
	{
		EnsureEquipmentType(slot);
		return _slots.GetValueOrDefault(slot);
	}

	/// <summary>
	/// Wears <paramref name="item"/> in <paramref name="slot"/>, or empties the slot when
	/// <paramref name="item"/> is <c>null</c>. The item's type must match the slot.
	/// </summary>
	public void Set(ItemType slot, ItemInstance? item)
	{
		EnsureEquipmentType(slot);

		if (item is null)
		{
			_slots.Remove(slot);
			return;
		}

		if (item.Type != slot)
			throw new GameActionException(
				$"Item '{item.Definition.Id}' of type {item.Type} cannot be worn in the {slot} slot.");

		_slots[slot] = item;
	}

	/// <summary>
	/// Wears <paramref name="item"/> in the slot matching its type. Throws when the item is
	/// not equipment.
	/// </summary>
	public void Equip(ItemInstance item)
	{
		ArgumentNullException.ThrowIfNull(item);

		if (!item.Type.IsEquipment())
			throw new GameActionException(
				$"Item '{item.Definition.Id}' is not equipment.");

		Set(item.Type, item);
	}

	/// <summary>
	/// Wears <paramref name="item"/> in <paramref name="slot"/> without checking the item's
	/// type. Used while loading, when the item is still a stub holding only its id.
	/// </summary>
	internal void SetResolved(ItemType slot, ItemInstance? item)
	{
		EnsureEquipmentType(slot);

		if (item is null)
			_slots.Remove(slot);
		else
			_slots[slot] = item;
	}

	/// <summary>Every item currently worn, in no particular order.</summary>
	public IReadOnlyCollection<ItemInstance> WornItems => _slots.Values;

	public ItemInstance? Light
	{
		get => Get(ItemType.EquipmentLight);
		set => Set(ItemType.EquipmentLight, value);
	}

	public ItemInstance? Finger
	{
		get => Get(ItemType.EquipmentFinger);
		set => Set(ItemType.EquipmentFinger, value);
	}

	public ItemInstance? Neck
	{
		get => Get(ItemType.EquipmentNeck);
		set => Set(ItemType.EquipmentNeck, value);
	}

	public ItemInstance? Head
	{
		get => Get(ItemType.EquipmentHead);
		set => Set(ItemType.EquipmentHead, value);
	}

	public ItemInstance? Cloak
	{
		get => Get(ItemType.EquipmentCloak);
		set => Set(ItemType.EquipmentCloak, value);
	}

	public ItemInstance? Body
	{
		get => Get(ItemType.EquipmentBody);
		set => Set(ItemType.EquipmentBody, value);
	}

	public ItemInstance? Legs
	{
		get => Get(ItemType.EquipmentLegs);
		set => Set(ItemType.EquipmentLegs, value);
	}

	public ItemInstance? Feet
	{
		get => Get(ItemType.EquipmentFeet);
		set => Set(ItemType.EquipmentFeet, value);
	}

	public ItemInstance? Arms
	{
		get => Get(ItemType.EquipmentArms);
		set => Set(ItemType.EquipmentArms, value);
	}

	public ItemInstance? Hands
	{
		get => Get(ItemType.EquipmentHands);
		set => Set(ItemType.EquipmentHands, value);
	}

	public ItemInstance? Waist
	{
		get => Get(ItemType.EquipmentWaist);
		set => Set(ItemType.EquipmentWaist, value);
	}

	public ItemInstance? Weapon
	{
		get => Get(ItemType.EquipmentWeapon);
		set => Set(ItemType.EquipmentWeapon, value);
	}

	public ItemInstance? Shield
	{
		get => Get(ItemType.EquipmentShield);
		set => Set(ItemType.EquipmentShield, value);
	}

	private static void EnsureEquipmentType(ItemType slot)
	{
		if (!slot.IsEquipment())
			throw new ArgumentOutOfRangeException(
				nameof(slot),
				$"'{slot}' is not an equipment slot.");
	}
}
