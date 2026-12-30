namespace AbarimMUD.Model;

/// <summary>
/// A mobile definition as the rest of the game sees it: either a global <see cref="Mobile"/>
/// or an <see cref="AreaMobile"/> variant. Both expose the same read-only surface, so code
/// that spawns or describes mobiles does not care which one it holds.
/// </summary>
public interface IMobile
{
	/// <summary>
	/// Raised when a stat that feeds <see cref="CreatureStats"/> changes (for example
	/// <see cref="Hitpoints"/>, armour, damage reduction or attacks), so live instances can
	/// discard their cached stats.
	/// </summary>
	event Action? StatsChanged;

	/// <summary>Short name used in actions, for example "a gray wolf".</summary>
	string ShortName { get; }

	/// <summary>Room-view sentence, or <c>null</c> when the short-name fallback is used.</summary>
	string? LongName { get; }

	/// <summary>Description shown when the mobile is examined.</summary>
	string Description { get; }

	/// <summary>Words a player can use to refer to the mobile.</summary>
	IReadOnlyList<string> Keywords { get; }

	int Level { get; }

	/// <summary>Explicit experience award, or <c>null</c> when it is auto-calculated.</summary>
	long? Experience { get; }

	/// <summary>The experience awarded to the creature that deals the killing blow.</summary>
	long CalculateXpAward();

	/// <summary>Gold awarded to the creature that deals the killing blow.</summary>
	long Gold { get; }

	/// <summary>Maximum mana.</summary>
	int Mana { get; }

	/// <summary>Abilities this mobile knows, mapped to their power.</summary>
	IReadOnlyDictionary<Ability, int> Abilities { get; }

	/// <summary>Maximum hit points.</summary>
	int Hitpoints { get; }

	/// <summary>How hard the mobile is to hit.</summary>
	int ArmorClass { get; }

	/// <summary>Percentage of incoming damage the mobile shrugs off, 0–100.</summary>
	int DamageReduction { get; }

	/// <summary>The mobile's sex, or <c>null</c> for neuter.</summary>
	Sex? Sex { get; }

	/// <summary>Behavior flags for this mobile (including any area-mobile override).</summary>
	MobileFlags Flags { get; }

	/// <summary>How this mobile reacts to players entering its room.</summary>
	AggroType AggroType { get; }

	/// <summary>The attacks the mobile makes.</summary>
	IReadOnlyList<Attack> Attacks { get; }

	/// <summary>The shop this mobile keeps, if any.</summary>
	Shop? Shop { get; }

	/// <summary>Items that may drop when a player kills this mobile.</summary>
	IReadOnlyList<LootEntry> Loot { get; }

	/// <summary>True when <paramref name="keyword"/> starts one of the mobile's keywords.</summary>
	bool MatchesKeyword(string keyword);

	/// <summary>The text shown in the room view for this mobile.</summary>
	string GetRoomDescription();
}
