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

	/// <summary>Maximum hit points from the definition.</summary>
	public override int NaturalHitpoints => Definition.Hitpoints;

	/// <summary>Mobiles have no mana by default.</summary>
	public override int NaturalMana => 0;

	/// <summary>Mobiles have no movement points by default.</summary>
	public override int NaturalMoves => 0;

	/// <summary>The text shown for this mobile in the room view.</summary>
	public override string GetRoomDescription() => Definition.GetRoomDescription();

	protected override CreatureStats CreateStats()
	{
		var settings = GameContext.Game.Settings;
		var bonusHitpoints = CreatureStats.SumWornAffects(Equipment, ModifierType.Hitpoints);
		var bonusMana = CreatureStats.SumWornAffects(Equipment, ModifierType.Mana);
		var bonusMoves = CreatureStats.SumWornAffects(Equipment, ModifierType.Moves);
		var armorClassBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.ArmorClass);
		var damageReductionBonus = CreatureStats.SumWornAffects(Equipment, ModifierType.DamageReduction);
		var backstabCount = CreatureStats.SumWornAffects(Equipment, ModifierType.BackstabCount);
		var hitpointsRegenPercent = settings.HitpointsRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.HitpointsRegenPercent);
		var manaRegenPercent = settings.ManaRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.ManaRegenPercent);
		var movesRegenPercent = settings.MovesRegenPercentPerMinute
			+ CreatureStats.SumWornAffects(Equipment, ModifierType.MovesRegenPercent);
		var hitpointsRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.HitpointsRegenAbsolute);
		var manaRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.ManaRegenAbsolute);
		var movesRegenAbsolute = CreatureStats.SumWornAffects(Equipment, ModifierType.MovesRegenAbsolute);

		return new CreatureStats(
			NaturalHitpoints + bonusHitpoints,
			NaturalMana + bonusMana,
			NaturalMoves + bonusMoves,
			Definition.ArmorClass + armorClassBonus,
			Definition.DamageReduction + damageReductionBonus,
			backstabCount,
			hitpointsRegenPercent,
			manaRegenPercent,
			movesRegenPercent,
			hitpointsRegenAbsolute,
			manaRegenAbsolute,
			movesRegenAbsolute,
			Definition.Attacks);
	}
}
