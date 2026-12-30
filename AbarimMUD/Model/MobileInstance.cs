namespace AbarimMUD.Model;

/// <summary>
/// A live mobile in the world. It pairs an <see cref="IMobile"/> definition (a global
/// <see cref="Mobile"/> or an <see cref="AreaMobile"/>) with the room it currently occupies
/// and its current hit points, so it can move between rooms while the game runs.
/// </summary>
public sealed class MobileInstance : Creature
{
	private Inventory? _shopInventory;

	public MobileInstance(IMobile definition, Room currentRoom)
		: base(currentRoom)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
		Definition.StatsChanged += OnDefinitionStatsChanged;
		RestoreAll();
	}

	/// <summary>The mobile definition this instance was spawned from.</summary>
	public IMobile Definition { get; }

	/// <summary>Warning progress while this protective mobile is watching a target.</summary>
	public ProtectiveState? ProtectiveState { get; set; }

	/// <summary>Seconds remaining before this healer may cast again.</summary>
	public int HealCooldownSeconds { get; set; }

	/// <summary>The shop this mobile keeps, if any.</summary>
	public Shop? Shop => Definition.Shop;

	/// <summary>
	/// Live stock of the shopkeeper's limited items, seeded from the shop definition and
	/// changed by buying and selling. Unlimited items are not stored here.
	/// </summary>
	public Inventory ShopInventory
	{
		get
		{
			if (_shopInventory is null)
			{
				_shopInventory = new Inventory();
				if (Shop is { LimitedItems: { } limited })
				{
					foreach (var entry in limited.Entries)
						_shopInventory.Add(new ItemInstance(entry.Item.Definition), entry.Quantity);
				}
			}

			return _shopInventory;
		}
	}

	/// <summary>Finds the shop item at the 1-based shop list <paramref name="number"/>.</summary>
	public ItemInstance? GetShopItemByNumber(int number)
	{
		if (number < 1 || Shop is not { } shop)
			return null;

		var index = number - 1;
		if (index < shop.UnlimitedItems.Count)
			return new ItemInstance(shop.UnlimitedItems[index]);

		index -= shop.UnlimitedItems.Count;
		return index < ShopInventory.Entries.Count
			? ShopInventory.Entries[index].Item
			: null;
	}

	/// <summary>Finds every shop item whose keywords match <paramref name="keyword"/>.</summary>
	public IReadOnlyList<ItemInstance> GetShopItemsByKeyword(string keyword)
	{
		if (string.IsNullOrWhiteSpace(keyword) || Shop is not { } shop)
			return Array.Empty<ItemInstance>();

		var matches = new List<ItemInstance>();
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var item in shop.UnlimitedItems)
		{
			if (item.MatchesKeyword(keyword) && seen.Add(item.Id))
				matches.Add(new ItemInstance(item));
		}

		foreach (var entry in ShopInventory.Entries)
		{
			if (entry.Item.MatchesKeyword(keyword) && seen.Add(entry.Item.Definition.Id))
				matches.Add(entry.Item);
		}

		return matches;
	}

	/// <summary>Finds the first shop item whose keywords match <paramref name="keyword"/>.</summary>
	public ItemInstance? GetShopItemByKeyword(string keyword) =>
		GetShopItemsByKeyword(keyword).FirstOrDefault();

	/// <summary>
	/// Adjusts the shopkeeper's limited stock by <paramref name="quantity"/>. Unlimited
	/// items are ignored because they have no stock.
	/// </summary>
	public void ShopAddItem(ItemInstance item, int quantity)
	{
		ArgumentNullException.ThrowIfNull(item);

		if (Shop is { } shop
			&& shop.UnlimitedItems.Any(definition =>
				string.Equals(definition.Id, item.Definition.Id, StringComparison.OrdinalIgnoreCase)))
		{
			return;
		}

		ShopInventory.Add(item, quantity);
	}

	/// <summary>Discards cached stats when the definition's stats change.</summary>
	private void OnDefinitionStatsChanged() => InvalidateStats();

	/// <summary>
	/// Stops listening to the definition. Called when the instance is removed from the world
	/// (for example when it dies) so the definition no longer holds a reference to it.
	/// </summary>
	internal void DetachDefinition() => Definition.StatsChanged -= OnDefinitionStatsChanged;

	public override string Name => Definition.ShortName;

	/// <summary>Mobiles are matched by their definition's keywords.</summary>
	public override bool MatchesKeyword(string keyword) => Definition.MatchesKeyword(keyword);

	/// <summary>The mobile's keywords.</summary>
	public override IReadOnlyList<string> Keywords => Definition.Keywords;

	/// <summary>The mobile's description, shown when it is examined.</summary>
	public override string? LookDescription => Definition.Description;

	/// <summary>The text shown for this mobile in the room view.</summary>
	public override string GetRoomDescription() => Definition.GetRoomDescription();

	protected override CreatureStats CreateStats()
	{
		var settings = GameContext.Game.Settings;
		var naturalHitpoints = Definition.Hitpoints;
		var naturalMana = Definition.Mana;
		var bonusHitpoints = CreatureStats.SumWornAffects(Equipment, ModifierType.Hitpoints)
			+ SumTemporaryAffects(ModifierType.Hitpoints);
		var bonusMana = CreatureStats.SumWornAffects(Equipment, ModifierType.Mana)
			+ SumTemporaryAffects(ModifierType.Mana);
		var bonusMoves = CreatureStats.SumWornAffects(Equipment, ModifierType.Moves)
			+ SumTemporaryAffects(ModifierType.Moves);
		var armorClassBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.ArmorClass)
			+ SumTemporaryAffects(ModifierType.ArmorClass);
		var damageReductionBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.DamageReduction)
			+ SumTemporaryAffects(ModifierType.DamageReduction);
		var spellBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.SpellBonus)
			+ SumTemporaryAffects(ModifierType.SpellBonus);
		var healBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.HealBonus)
			+ SumTemporaryAffects(ModifierType.HealBonus);
		var backstabCount = CreatureStats.SumWornAffects(Equipment, ModifierType.BackstabCount)
			+ SumTemporaryAffects(ModifierType.BackstabCount);
		var hitpointsRegenPercent = settings.HitpointsRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.HitpointsRegenPercent)
			+ SumTemporaryAffects(ModifierType.HitpointsRegenPercent);
		var manaRegenPercent = settings.ManaRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.ManaRegenPercent)
			+ SumTemporaryAffects(ModifierType.ManaRegenPercent);
		var movesRegenPercent = settings.MovesRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.MovesRegenPercent)
			+ SumTemporaryAffects(ModifierType.MovesRegenPercent);
		var hitpointsRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.HitpointsRegenAbsolute)
			+ SumTemporaryAffects(ModifierType.HitpointsRegenAbsolute);
		var manaRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.ManaRegenAbsolute)
			+ SumTemporaryAffects(ModifierType.ManaRegenAbsolute);
		var movesRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.MovesRegenAbsolute)
			+ SumTemporaryAffects(ModifierType.MovesRegenAbsolute);
		var hitpointsRegenAbsolute2 = CreatureStats.SumWornAffects(Equipment, ModifierType.HitpointsRegenAbsolute2)
			+ SumTemporaryAffects(ModifierType.HitpointsRegenAbsolute2);
		var manaRegenAbsolute2 = CreatureStats.SumWornAffects(Equipment, ModifierType.ManaRegenAbsolute2)
			+ SumTemporaryAffects(ModifierType.ManaRegenAbsolute2);
		var movesRegenAbsolute2 = CreatureStats.SumWornAffects(Equipment, ModifierType.MovesRegenAbsolute2)
			+ SumTemporaryAffects(ModifierType.MovesRegenAbsolute2);

		return new CreatureStats(
			naturalHitpoints,
			naturalMana,
			0,
			naturalHitpoints + bonusHitpoints,
			naturalMana + bonusMana,
			bonusMoves,
			Definition.ArmorClass + armorClassBonus,
			Definition.DamageReduction + damageReductionBonus,
			spellBonus,
			healBonus,
			backstabCount,
			hitpointsRegenPercent,
			manaRegenPercent,
			movesRegenPercent,
			hitpointsRegenAbsolute,
			manaRegenAbsolute,
			movesRegenAbsolute,
			hitpointsRegenAbsolute2,
			manaRegenAbsolute2,
			movesRegenAbsolute2,
			Definition.Attacks);
	}
}
