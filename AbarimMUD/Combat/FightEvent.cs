using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>What happened in a fight at one moment.</summary>
public enum FightEventKind
{
	Miss,
	Hit,
	Death,
	Bury,
	Experience,
	LevelUp,
	Gold,
	Loot,
}

/// <summary>
/// One event of a fight. Recipients render it from their own point of view (the attacker
/// sees "you hit", the victim sees "hits you", onlookers see "hits them"). The extra
/// <see cref="Experience"/>, <see cref="LevelUp"/>, <see cref="Gold"/> and
/// <see cref="LootItem"/> values are set on their events.
/// </summary>
public readonly record struct FightEvent(
	FightEventKind Kind,
	Creature Attacker,
	Creature Defender,
	AttackType AttackType,
	int Damage,
	long Experience = 0,
	LevelUpGain? LevelUp = null,
	long Gold = 0,
	Item? LootItem = null);
