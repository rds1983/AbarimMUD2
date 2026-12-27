namespace AbarimMUD.Model;

/// <summary>
/// A live mobile in the world. It pairs an <see cref="IMobile"/> definition (a global
/// <see cref="Mobile"/> or an <see cref="AreaMobile"/>) with the room it currently occupies
/// and its current hit points, so it can move between rooms while the game runs.
/// </summary>
public sealed class MobileInstance : Creature
{
	public MobileInstance(IMobile definition, Room currentRoom)
		: base(currentRoom)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
		Definition.StatsChanged += OnDefinitionStatsChanged;
		RestoreAll();
	}

	/// <summary>The mobile definition this instance was spawned from.</summary>
	public IMobile Definition { get; }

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
			0,
			0,
			naturalHitpoints + bonusHitpoints,
			bonusMana,
			bonusMoves,
			Definition.ArmorClass + armorClassBonus,
			Definition.DamageReduction + damageReductionBonus,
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
