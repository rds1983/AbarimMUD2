using System.Text.Json.Serialization;
using AbarimMUD.Console;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A player character. It is a <see cref="Creature"/> like a mobile, so it has hit points,
/// mana and moves and can move through the world; it additionally belongs to an account and
/// is controlled by a session while online.
/// </summary>
public sealed class Player : Creature
{
	public Player()
		: base(null)
	{
		_skills = new SkillCollection(InvalidateDerived);
	}

	/// <summary>The player's name. Also their <see cref="Creature.Name"/>.</summary>
	public override string Name { get; set; } = string.Empty;

	/// <summary>Optional description shown when another player examines this one.</summary>
	public string? Description { get; set; }

	/// <summary>The player's sex.</summary>
	public Sex Sex { get; set; } = Sex.Male;

	/// <summary>Player level, at least 1.</summary>
	public int Level
	{
		get => _level;
		set
		{
			_level = value;
			InvalidateStats();
		}
	}

	private int _level = 1;

	/// <summary>Current experience toward the next level, stored as a 64-bit integer.</summary>
	public long Experience { get; set; }

	/// <summary>Unspent skill points, at least 0.</summary>
	public int SkillPoints { get; set; }

	/// <summary>Total skill points spent on training, at least 0.</summary>
	public int SkillPointsSpent { get; set; }

	/// <summary>Gold carried, stored as a 64-bit integer.</summary>
	public long Gold { get; set; }

	/// <summary>
	/// Adds experience and applies every level up it earns, subtracting each reached level's
	/// cost and returning the gains for each level reached. Any remainder carries toward the
	/// next level. Level ups change the level (invalidating cached stats so maximum
	/// attributes recompute from the class and new level); current attributes stay as they are.
	/// </summary>
	public IReadOnlyList<LevelUpGain> GainExperience(long amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Experience must be non-negative.");

		if (amount == 0)
			return Array.Empty<LevelUpGain>();

		Experience += amount;
		var game = GameContext.Game;
		var levelUps = new List<LevelUpGain>();

		while (game.TryGetLevelCost(Level + 1, out var nextLevel) && Experience >= nextLevel.Experience)
		{
			Experience -= nextLevel.Experience;
			Level++;

			var skillPoints = 1 + (Level % 10 == 0 ? 1 : 0);
			SkillPoints += skillPoints;

			levelUps.Add(new LevelUpGain(
				Level,
				Class.HitpointsPerLevel,
				Class.ManaPerLevel,
				Class.MovesPerLevel,
				skillPoints));
		}

		Save();
		return levelUps;
	}

	/// <summary>Persists this player through the configured store, when one is set.</summary>
	public void Save() => GameContext.StoreOrDefault?.SavePlayer(Account.Name, this);

	/// <summary>Adds gold and saves the player.</summary>
	public void GainGold(long amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Gold must be non-negative.");

		if (amount == 0)
			return;

		Gold += amount;
		Save();
	}

	/// <summary>
	/// Spends <paramref name="amount"/> gold, returning false and spending nothing when the
	/// player does not have enough.
	/// </summary>
	public bool TrySpendGold(long amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Gold cost must be non-negative.");

		if (Gold < amount)
			return false;

		Gold -= amount;
		return true;
	}

	/// <summary>When the player was created, in UTC.</summary>
	public DateTime CreationDateTime { get; set; }

	/// <summary>When the player last entered the game, in UTC. Null if never played.</summary>
	public DateTime? LastLoginDateTime { get; set; }

	/// <summary>
	/// The player's class. Serialized as just its id; the loader resolves the stub to the
	/// real class and rejects players whose class is missing or unknown.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass Class
	{
		get => _class;
		set
		{
			_class = value;
			InvalidateDerived();
		}
	}

	private PlayerClass _class = new();

	/// <summary>
	/// The skills the player has trained and their levels in them. A new player starts with
	/// their class's starting skills at level 1. Changes invalidate the cached stats.
	/// </summary>
	public SkillCollection Skills
	{
		get => _skills;
		set
		{
			_skills = value ?? new SkillCollection();
			_skills.OnChanged(InvalidateDerived);
			foreach (var skill in _skills)
				skill.Changed = InvalidateDerived;
			InvalidateDerived();
		}
	}

	private SkillCollection _skills;

	/// <summary>
	/// The ability automatically used in fights, or <c>null</c> when no fight skill is set.
	/// Serialized as just its id and resolved to the real ability at load.
	/// </summary>
	[JsonConverter(typeof(AbilityRefConverter))]
	public Ability? FightSkill { get; set; }

	/// <summary>
	/// The healing spell automatically cast on this player while badly wounded, or <c>null</c>
	/// when auto-healing is not active. This is transient and is cleared by actions, attacks,
	/// reaching the health threshold or running out of mana.
	/// </summary>
	[JsonIgnore]
	public Ability? AutoHealSpell { get; set; }

	/// <summary>True when hit points are more than 10% below maximum.</summary>
	[JsonIgnore]
	public bool NeedsAutoHeal => CurrentHitpoints * 10 < MaxHitpoints * 9;

	/// <summary>Stops auto-healing and tells the player why it was interrupted.</summary>
	public void InterruptAutoHeal(string reason)
	{
		if (AutoHealSpell is null)
			return;

		AutoHealSpell = null;
		Session?.SendExternal($"Auto-heal interrupted: {reason}.");
	}

	/// <summary>Stops auto-healing after reaching the health threshold and tells the player.</summary>
	public void CompleteAutoHeal()
	{
		if (AutoHealSpell is null)
			return;

		AutoHealSpell = null;
		Session?.SendExternal("The healing warmth fades as your wounds close and you feel steady again.");
	}

	/// <summary>
	/// Keyword of the stab-capable weapon backstab should use when the wielded weapon cannot
	/// stab. Empty when no stab weapon is selected.
	/// </summary>
	public string StabWeapon { get; set; } = string.Empty;

	/// <summary>When true, aggro mobiles do not attack this player.</summary>
	public bool IgnoreAggro { get; set; }

	/// <summary>Discards cached values derived from the player's class and skills.</summary>
	private void InvalidateDerived()
	{
		InvalidateStats();
		_knownAbilities = null;
	}

	private Dictionary<Ability, int>? _knownAbilities;

	/// <summary>
	/// Abilities the player knows — from class prime abilities and trained skills — with their
	/// power summed. What a power means depends on the ability (for example kick damage).
	/// Computed on demand and cached until the class or a skill changes.
	/// </summary>
	[JsonIgnore]
	public IReadOnlyDictionary<Ability, int> KnownAbilities =>
		_knownAbilities ??= BuildKnownAbilities();

	private Dictionary<Ability, int> BuildKnownAbilities()
	{
		var result = new Dictionary<Ability, int>();
		foreach (var (ability, power) in Class.PrimeAbilities)
		{
			if (ability is null)
				continue;

			result[ability] = result.GetValueOrDefault(ability) + power;
		}

		foreach (var playerSkill in Skills)
		{
			var levels = playerSkill.Skill.Levels;
			var reached = Math.Clamp(playerSkill.Level, 0, levels.Count);
			for (var i = 0; i < reached; i++)
			{
				foreach (var (ability, power) in levels[i].Abilities)
				{
					if (ability is null)
						continue;

					result[ability] = result.GetValueOrDefault(ability) + power;
				}
			}
		}

		return result;
	}

	[JsonIgnore]
	public Account Account { get; set; } = new();

	/// <summary>
	/// The session controlling this player while they are in the game, or <c>null</c> when
	/// they are offline.
	/// </summary>
	[JsonIgnore]
	public GameSession? Session { get; set; }

	public Role Role { get; set; } = Role.Player;

	[JsonIgnore]
	public override string? LookDescription => Description;

	/// <summary>Players are matched by the start of their name, ignoring case.</summary>
	public override bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Name.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase);

	/// <summary>A player is referred to simply by their name.</summary>
	[JsonIgnore]
	public override IReadOnlyList<string> Keywords => new[] { Name };

	/// <summary>The text shown for this player in the room view.</summary>
	public override string GetRoomDescription() => $"{Name} is here.";

	protected override CreatureStats CreateStats()
	{
		var settings = GameContext.Game.Settings;
		var naturalHitpoints = Class.StartingHitpoints + Class.HitpointsPerLevel * (Level - 1);
		var naturalMana = Class.StartingMana + Class.ManaPerLevel * (Level - 1);
		var naturalMoves = Class.StartingMoves + Class.MovesPerLevel * (Level - 1);
		var bonusHitpoints = Total(ModifierType.Hitpoints);
		var bonusMana = Total(ModifierType.Mana);
		var bonusMoves = Total(ModifierType.Moves);
		var armorClass = Total(ModifierType.ArmorClass);
		var damageReduction = Total(ModifierType.DamageReduction);
		var spellBonus = Total(ModifierType.SpellBonus);
		var healBonus = Total(ModifierType.HealBonus);
		var backstabCount = Total(ModifierType.BackstabCount);
		var hitpointsRegenPercent = settings.HitpointsRegenPercentPerMinute
			+ Total(ModifierType.HitpointsRegenPercent);
		var manaRegenPercent = settings.ManaRegenPercentPerMinute
			+ Total(ModifierType.ManaRegenPercent);
		var movesRegenPercent = settings.MovesRegenPercentPerMinute
			+ Total(ModifierType.MovesRegenPercent);
		var hitpointsRegenAbsolute = Total(ModifierType.HitpointsRegenAbsolute);
		var manaRegenAbsolute = Total(ModifierType.ManaRegenAbsolute);
		var movesRegenAbsolute = Total(ModifierType.MovesRegenAbsolute);
		var hitpointsRegenAbsolute2 = Total(ModifierType.HitpointsRegenAbsolute2);
		var manaRegenAbsolute2 = Total(ModifierType.ManaRegenAbsolute2);
		var movesRegenAbsolute2 = Total(ModifierType.MovesRegenAbsolute2);

		return new CreatureStats(
			naturalHitpoints,
			naturalMana,
			naturalMoves,
			naturalHitpoints + bonusHitpoints,
			naturalMana + bonusMana,
			naturalMoves + bonusMoves,
			armorClass,
			damageReduction,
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
			BuildAttacks());
	}

	/// <summary>Sum of a modifier across worn equipment, trained skills and class bonuses.</summary>
	private int Total(ModifierType modifier) =>
		CreatureStats.SumWornAffects(Equipment, modifier)
		+ CreatureStats.SumSkillModifiers(Skills, modifier)
		+ Class.PrimeModifiers.GetValueOrDefault(modifier)
		+ SumTemporaryAffects(modifier);

	/// <summary>
	/// The largest single value of a modifier across worn equipment, trained skills and class
	/// bonuses (not their sum). Used where a bigger value replaces rather than stacks.
	/// </summary>
	private int Max(ModifierType modifier) =>
		Math.Max(
			Math.Max(
				CreatureStats.MaxWornAffects(Equipment, modifier),
				CreatureStats.MaxSkillModifiers(Skills, modifier)),
			Math.Max(Class.PrimeModifiers.GetValueOrDefault(modifier), MaxTemporaryAffects(modifier)));

	/// <summary>Turns the worn weapon (or bare hands) into the player's attack.</summary>
	private IReadOnlyList<Attack> BuildAttacks()
	{
		// Generic AttackBonus/Damage/AttacksCount apply always; Weapon* apply only when
		// armed, MartialArts* only unarmed. Both worn gear and skills contribute.
		var genericBonus = Total(ModifierType.AttackBonus);
		var genericDamage = Total(ModifierType.Damage);
		var genericExtraAttacks = Total(ModifierType.AttacksCount);
		var weapon = Equipment.Weapon?.Definition;

		Attack attack;
		if (weapon is { DamageRange: { } damage, AttackType: { } attackType })
		{
			attack = new Attack
			{
				AttackType = attackType,
				AttackBonus = genericBonus + Total(ModifierType.WeaponAttackBonus),
				MinimumDamage = damage.Min + genericDamage + Total(ModifierType.WeaponDamage),
				MaximumDamage = damage.Max + genericDamage + Total(ModifierType.WeaponDamage),
				Count = 1 + genericExtraAttacks + Total(ModifierType.WeaponAttacksCount),
			};
		}
		else
		{
			// Unarmed: a basic martial-arts strike using the configured bare-handed damage
			// range. Minimum/maximum damage modifiers take the largest value rather than
			// adding, then the additive damage modifiers apply on top.
			var settings = GameContext.Game.Settings;
			var baseMinimum = Math.Max(
				settings.UnarmedMinDamage, Max(ModifierType.MartialArtsMinimumDamage));
			var baseMaximum = Math.Max(
				settings.UnarmedMaxDamage, Max(ModifierType.MartialArtsMaximumDamage));
			baseMaximum = Math.Max(baseMaximum, baseMinimum);
			attack = new Attack
			{
				AttackType = AttackType.Punch,
				AttackBonus = genericBonus + Total(ModifierType.MartialArtsAttackBonus),
				MinimumDamage = baseMinimum + genericDamage
					+ Total(ModifierType.MartialArtsDamage),
				MaximumDamage = baseMaximum + genericDamage
					+ Total(ModifierType.MartialArtsDamage),
				Count = 1 + genericExtraAttacks + Total(ModifierType.MartialArtsAttacksCount),
			};
		}

		attack.Count = Math.Max(1, attack.Count);
		return new[] { attack };
	}

	public void Validate()
	{
		Name = NameRules.Normalize(Name);

		if (Name.Length == 0)
			throw new GameDataException("Player name must not be empty.");

		if (string.IsNullOrWhiteSpace(Account.Name))
			throw new GameDataException($"Player '{Name}' must link to an account.");

		if (!Enum.IsDefined(this.Role))
			throw new GameDataException($"Player '{Name}' has an unknown role '{this.Role}'.");

		if (!Enum.IsDefined(this.Sex))
			throw new GameDataException($"Player '{Name}' has an unknown sex '{this.Sex}'.");

		if (Level < 1)
			throw new GameDataException($"Player '{Name}' must have a level of at least 1.");

		if (Experience < 0)
			throw new GameDataException($"Player '{Name}' experience must be non-negative.");

		if (SkillPoints < 0)
			throw new GameDataException($"Player '{Name}' skill points must be non-negative.");

		if (SkillPointsSpent < 0)
			throw new GameDataException($"Player '{Name}' spent skill points must be non-negative.");

		if (Gold < 0)
			throw new GameDataException($"Player '{Name}' gold must be non-negative.");
	}
}
