using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A mobile (non-player creature or NPC) definition. Stored one-per-file under
/// <c>Data/mobiles/</c>.
/// </summary>
public sealed class Mobile : IMobile
{
	/// <summary>Symbolic id such as <c>grayWolf</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Short name used in actions, for example "a gray wolf bites you very hard."</summary>
	public string ShortName { get; set; } = string.Empty;

	/// <summary>
	/// Long name used in the room view, for example "a gray wolf growls at you.".
	/// When absent, the room view falls back to "{ShortName} is standing here.".
	/// </summary>
	public string? LongName { get; set; }

	/// <summary>Description shown when the mobile is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Words a player can use to refer to the mobile.</summary>
	public List<string> Keywords { get; set; } = new();

	IReadOnlyList<string> IMobile.Keywords => Keywords;

	/// <summary>Raised when a stat that feeds <see cref="CreatureStats"/> changes.</summary>
	public event Action? StatsChanged;

	private int _level = 1;

	/// <summary>
	/// Experience awarded to the creature that deals the killing blow (stored as a 64-bit
	/// integer and serialized with comma thousands separators). When <c>null</c>, the award
	/// is calculated from the mobile's stats by <see cref="CalculateXpAward"/>.
	/// </summary>
	[JsonConverter(typeof(NullableLongJsonConverter))]
	public long? Experience { get; set; }

	/// <summary>Gold awarded to the creature that deals the killing blow.</summary>
	public long Gold { get; set; }

	/// <summary>Mobile level, at least 1.</summary>
	public int Level
	{
		get => _level;
		set
		{
			if (_level == value)
				return;
			_level = value;
			StatsChanged?.Invoke();
		}
	}

	/// <summary>The mobile's sex, used for pronouns in messages. Left unset it reads as neuter
	/// ("it"); set it for humanoids so they read as "he" or "she".</summary>
	public Sex? Sex { get; set; }

	/// <summary>Behavior flags for this mobile.</summary>
	public MobileFlags Flags { get; set; }

	/// <summary>How this mobile reacts to players entering its room.</summary>
	public AggroType AggroType { get; set; }

	/// <summary>The shop this mobile keeps, if any.</summary>
	[JsonConverter(typeof(ShopRefConverter))]
	public Shop? Shop { get; set; }

	/// <summary>Items that may drop when a player kills this mobile.</summary>
	public List<LootEntry> Loot { get; set; } = new();

	IReadOnlyList<LootEntry> IMobile.Loot => Loot;

	/// <summary>Abilities this mobile knows, mapped to their power.</summary>
	[JsonConverter(typeof(AbilityPowerMapConverter))]
	public Dictionary<Ability, int> Abilities { get; set; } = new();

	IReadOnlyDictionary<Ability, int> IMobile.Abilities => Abilities;

	private int _mana;

	/// <summary>Maximum mana, at least 0.</summary>
	public int Mana
	{
		get => _mana;
		set
		{
			if (_mana == value)
				return;
			_mana = value;
			StatsChanged?.Invoke();
		}
	}

	private int _hitpoints = 1;

	/// <summary>Maximum hit points, at least 1.</summary>
	public int Hitpoints
	{
		get => _hitpoints;
		set
		{
			if (_hitpoints == value)
				return;
			_hitpoints = value;
			StatsChanged?.Invoke();
		}
	}

	private int _armorClass;

	/// <summary>How hard the mobile is to hit.</summary>
	public int ArmorClass
	{
		get => _armorClass;
		set
		{
			if (_armorClass == value)
				return;
			_armorClass = value;
			StatsChanged?.Invoke();
		}
	}

	private int _damageReduction;

	/// <summary>Percentage of incoming damage the mobile shrugs off, 0–100.</summary>
	public int DamageReduction
	{
		get => _damageReduction;
		set
		{
			if (_damageReduction == value)
				return;
			_damageReduction = value;
			StatsChanged?.Invoke();
		}
	}

	private List<Attack> _attacks = new();

	/// <summary>
	/// Attacks the mobile makes. Identical attacks share one entry whose
	/// <see cref="Attack.Count"/> records how many times it is made.
	/// </summary>
	public List<Attack> Attacks
	{
		get => _attacks;
		set
		{
			if (ReferenceEquals(_attacks, value))
				return;
			_attacks = value ?? new();
			StatsChanged?.Invoke();
		}
	}

	IReadOnlyList<Attack> IMobile.Attacks => Attacks;

	/// <summary>
	/// True when <paramref name="keyword"/> is the start of one of this mobile's keywords,
	/// ignoring case (so "gua" and "g" both match "guard").
	/// </summary>
	public bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Keywords is not null
		&& Keywords.Any(k => k.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>The text shown in the room view for this mobile.</summary>
	public string GetRoomDescription() =>
		string.IsNullOrWhiteSpace(LongName)
			? $"{ShortName} is standing here."
			: LongName;

	/// <summary>
	/// The experience award for killing this mobile: its explicit <see cref="Experience"/>
	/// when set, otherwise a value calculated from its hit points, armour, and attacks.
	/// </summary>
	public long CalculateXpAward() => Experience ?? CalculateAutoXpAward();

	private long CalculateAutoXpAward()
	{
		// The previous game's XP multiplier was 1 in its shipped settings.
		long xpAward = Hitpoints;

		var k = 1.0 + ((ArmorClass + DamageReduction) / 100.0);
		xpAward = (long)(k * xpAward);

		long attackXpFactor = 0;
		foreach (var attack in Attacks)
		{
			k = 1.0 + (attack.AttackBonus / 100.0);
			attackXpFactor += (long)(k * attack.AverageDamage);
		}

		xpAward *= attackXpFactor;

		xpAward /= 10;

		if (xpAward < 10)
			xpAward = 10;

		return xpAward;
	}

	/// <summary>
	/// Merges attacks that match in every field except <see cref="Attack.Count"/>,
	/// summing their counts so each distinct attack appears once.
	/// </summary>
	public void GroupAttacks()
	{
		if (Attacks is null)
			return;

		var grouped = new List<Attack>(Attacks.Count);
		foreach (var attack in Attacks)
		{
			var existing = grouped.Find(g => g.HasSameValues(attack));
			if (existing is null)
				grouped.Add(attack);
			else
				existing.Count += attack.Count;
		}

		Attacks = grouped;
	}

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Mobile id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Mobile id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(ShortName))
			throw new GameDataException($"Mobile '{Id}' must have a short name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Mobile '{Id}' must have a description.");

		if (Keywords is null || Keywords.Count == 0)
			throw new GameDataException($"Mobile '{Id}' must have at least one keyword.");

		foreach (var keyword in Keywords)
		{
			if (string.IsNullOrWhiteSpace(keyword))
				throw new GameDataException($"Mobile '{Id}' has a blank keyword.");
		}

		if (Level < 1)
			throw new GameDataException($"Mobile '{Id}' must have a level of at least 1.");

		if (Experience is < 0)
			throw new GameDataException($"Mobile '{Id}' experience reward must be non-negative.");

		if (Gold < 0)
			throw new GameDataException($"Mobile '{Id}' gold reward must be non-negative.");

		if (Mana < 0)
			throw new GameDataException($"Mobile '{Id}' mana must be non-negative but was {Mana}.");

		if (Sex is { } sex && !Enum.IsDefined(sex))
			throw new GameDataException($"Mobile '{Id}' has an unknown sex '{sex}'.");

		if ((Flags & ~(MobileFlags.Sentinel | MobileFlags.Enchanter | MobileFlags.Healer)) != 0)
			throw new GameDataException($"Mobile '{Id}' has unknown flags '{Flags}'.");

		if (!Enum.IsDefined(AggroType))
			throw new GameDataException(
				$"Mobile '{Id}' has an unknown aggro type '{AggroType}'.");

		if (Shop is not null && string.IsNullOrWhiteSpace(Shop.Id))
			throw new GameDataException($"Mobile '{Id}' has a blank shop id.");

		if (Loot is null)
			Loot = new();

		foreach (var loot in Loot)
		{
			if (loot is null)
				throw new GameDataException($"Mobile '{Id}' has a null loot entry.");

			loot.Validate();
		}

		if (Abilities is null)
			Abilities = new();

		foreach (var ability in Abilities.Keys)
		{
			if (ability is null || string.IsNullOrWhiteSpace(ability.Id))
				throw new GameDataException($"Mobile '{Id}' has an ability with a blank id.");
		}

		if (Hitpoints < 1)
			throw new GameDataException($"Mobile '{Id}' must have at least 1 hitpoint.");

		if (ArmorClass < 0)
			throw new GameDataException($"Mobile '{Id}' must have a non-negative armor class.");

		if (DamageReduction is < 0 or > 100)
			throw new GameDataException(
				$"Mobile '{Id}' damage reduction must be between 0 and 100.");

		if (Attacks is null || Attacks.Count == 0)
			throw new GameDataException($"Mobile '{Id}' must have at least one attack.");

		foreach (var attack in Attacks)
		{
			if (attack is null)
				throw new GameDataException($"Mobile '{Id}' has a null attack.");

			if (!Enum.IsDefined(attack.AttackType))
				throw new GameDataException($"Mobile '{Id}' has an unknown attack type.");

			if (attack.Count < 1)
				throw new GameDataException(
					$"Mobile '{Id}' attack count must be at least 1.");

			if (attack.MinimumDamage < 0)
				throw new GameDataException(
					$"Mobile '{Id}' attack minimum damage must be non-negative.");

			if (attack.MaximumDamage < attack.MinimumDamage)
				throw new GameDataException(
					$"Mobile '{Id}' attack maximum damage must be at least its minimum damage.");
		}
	}
}
