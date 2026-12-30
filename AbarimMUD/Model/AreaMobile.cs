using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A variant of a global mobile that belongs to one area and is identified by a numeric id
/// within the area's <see cref="Area.IdRange"/>. Everything — level, hit points, armour,
/// damage and attacks — comes from the base mobile. An area mobile may override how it
/// appears (short and long names, description, keywords, sex and attack type), its behavior
/// flags, and the player class a guild master can train.
/// </summary>
public sealed class AreaMobile : IMobile
{
	/// <summary>The area-local numeric id; within the area's id range.</summary>
	public int Id { get; set; }

	/// <summary>Raised when a stat that feeds <see cref="CreatureStats"/> changes.</summary>
	public event Action? StatsChanged;

	private Mobile _mobile = new();

	/// <summary>The global mobile this variant is based on. Holds only the id until resolved.</summary>
	[JsonConverter(typeof(MobileRefConverter))]
	public Mobile Mobile
	{
		get => _mobile;
		set
		{
			var next = value ?? new();
			if (ReferenceEquals(_mobile, next))
				return;

			_mobile.StatsChanged -= OnBaseStatsChanged;
			_mobile = next;
			_mobile.StatsChanged += OnBaseStatsChanged;

			_attacks = null;
			StatsChanged?.Invoke();
		}
	}

	/// <summary>
	/// The player class whose skills this guild master can train. Holds only the id until
	/// the loader resolves it; <c>null</c> for area mobiles that are not trainers.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass? Class { get; set; }

	private void OnBaseStatsChanged()
	{
		_attacks = null;
		StatsChanged?.Invoke();
	}

	/// <summary>Overrides the base mobile's short name when set.</summary>
	[JsonPropertyName("shortName")]
	public string? ShortNameOverride { get; set; }

	/// <summary>Overrides the base mobile's long (room-view) name when set.</summary>
	[JsonPropertyName("longName")]
	public string? LongNameOverride { get; set; }

	/// <summary>Overrides the base mobile's description when set.</summary>
	[JsonPropertyName("description")]
	public string? DescriptionOverride { get; set; }

	/// <summary>Overrides the base mobile's keywords when non-empty.</summary>
	[JsonPropertyName("keywords")]
	public List<string>? KeywordsOverride { get; set; }

	/// <summary>Overrides the base mobile's sex when set.</summary>
	[JsonPropertyName("sex")]
	public Sex? SexOverride { get; set; }

	/// <summary>Overrides the base mobile's flags when set.</summary>
	[JsonPropertyName("flags")]
	public MobileFlags? FlagsOverride { get; set; }

	/// <summary>Overrides the base mobile's aggro behavior when set.</summary>
	[JsonPropertyName("aggroType")]
	public AggroType? AggroTypeOverride { get; set; }

	/// <summary>Overrides the attack type of every attack when set.</summary>
	[JsonPropertyName("attackType")]
	public AttackType? AttackTypeOverride
	{
		get => _attackTypeOverride;
		set
		{
			if (_attackTypeOverride == value)
				return;
			_attackTypeOverride = value;
			_attacks = null;
			StatsChanged?.Invoke();
		}
	}

	private AttackType? _attackTypeOverride;

	/// <summary>Overrides the base mobile's shop when set.</summary>
	[JsonPropertyName("shop")]
	[JsonConverter(typeof(ShopRefConverter))]
	public Shop? ShopOverride { get; set; }

	/// <summary>The effective shop this area mobile keeps.</summary>
	[JsonIgnore]
	public Shop? Shop => ShopOverride ?? Mobile.Shop;

	/// <summary>Overrides the base mobile's loot list entirely when set.</summary>
	[JsonPropertyName("loot")]
	public List<LootEntry>? LootOverride { get; set; }

	/// <summary>The loot this area mobile drops.</summary>
	[JsonIgnore]
	public IReadOnlyList<LootEntry> Loot => LootOverride ?? Mobile.Loot;

	[JsonIgnore]
	private IReadOnlyList<Attack>? _attacks;

	[JsonIgnore]
	public string ShortName => ShortNameOverride ?? Mobile.ShortName;

	[JsonIgnore]
	public string? LongName => LongNameOverride ?? Mobile.LongName;

	[JsonIgnore]
	public string Description => DescriptionOverride ?? Mobile.Description;

	[JsonIgnore]
	public IReadOnlyList<string> Keywords =>
		KeywordsOverride is { Count: > 0 } ? KeywordsOverride : Mobile.Keywords;

	[JsonIgnore]
	public int Level => Mobile.Level;

	[JsonIgnore]
	public long? Experience => Mobile.Experience;

	public long CalculateXpAward() => Mobile.CalculateXpAward();

	[JsonIgnore]
	public long Gold => Mobile.Gold;

	[JsonIgnore]
	public int Mana => Mobile.Mana;

	[JsonIgnore]
	public IReadOnlyDictionary<Ability, int> Abilities => Mobile.Abilities;

	[JsonIgnore]
	public int Hitpoints => Mobile.Hitpoints;

	[JsonIgnore]
	public int ArmorClass => Mobile.ArmorClass;

	[JsonIgnore]
	public int DamageReduction => Mobile.DamageReduction;

	[JsonIgnore]
	public Sex? Sex => SexOverride ?? Mobile.Sex;

	[JsonIgnore]
	public MobileFlags Flags => FlagsOverride ?? Mobile.Flags;

	/// <summary>Aggro behavior inherited from the base mobile unless overridden.</summary>
	[JsonIgnore]
	public AggroType AggroType => AggroTypeOverride ?? Mobile.AggroType;

	[JsonIgnore]
	public IReadOnlyList<Attack> Attacks => _attacks ??= BuildAttacks();

	private IReadOnlyList<Attack> BuildAttacks()
	{
		if (AttackTypeOverride is not { } attackType)
			return Mobile.Attacks;

		var attacks = new List<Attack>(Mobile.Attacks.Count);
		foreach (var attack in Mobile.Attacks)
		{
			attacks.Add(new Attack
			{
				AttackType = attackType,
				AttackBonus = attack.AttackBonus,
				MinimumDamage = attack.MinimumDamage,
				MaximumDamage = attack.MaximumDamage,
				Count = attack.Count,
			});
		}

		return attacks;
	}

	/// <summary>Area mobiles match by the start of one of their (possibly overridden) keywords.</summary>
	public bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Keywords.Any(k => k.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>The text shown in the room view for this mobile.</summary>
	public string GetRoomDescription() =>
		string.IsNullOrWhiteSpace(LongName)
			? $"{ShortName} is standing here."
			: LongName;

	public void Validate()
	{
		if (Id < 1)
			throw new GameDataException($"Area mobile id must be positive but was {Id}.");

		if (string.IsNullOrWhiteSpace(Mobile?.Id))
			throw new GameDataException($"Area mobile {Id} must reference a base mobile.");

		if (Class is not null && string.IsNullOrWhiteSpace(Class.Id))
			throw new GameDataException($"Area mobile {Id} has a blank class id.");

		if (KeywordsOverride is not null)
		{
			if (KeywordsOverride.Count == 0)
				throw new GameDataException(
					$"Area mobile {Id} has an empty keywords override; omit it to inherit the base keywords.");

			foreach (var keyword in KeywordsOverride)
			{
				if (string.IsNullOrWhiteSpace(keyword))
					throw new GameDataException($"Area mobile {Id} has a blank keyword.");
			}
		}

		if (AttackTypeOverride is { } attackType && !Enum.IsDefined(attackType))
			throw new GameDataException($"Area mobile {Id} has an unknown attack type '{attackType}'.");

		if (SexOverride is { } sex && !Enum.IsDefined(sex))
			throw new GameDataException($"Area mobile {Id} has an unknown sex '{sex}'.");

		if (FlagsOverride is { } flags
			&& (flags & ~(MobileFlags.Sentinel | MobileFlags.Enchanter | MobileFlags.Healer)) != 0)
			throw new GameDataException($"Area mobile {Id} has unknown flags '{flags}'.");

		if (AggroTypeOverride is { } aggroType && !Enum.IsDefined(aggroType))
			throw new GameDataException(
				$"Area mobile {Id} has an unknown aggro type '{aggroType}'.");

		if (ShopOverride is not null && string.IsNullOrWhiteSpace(ShopOverride.Id))
			throw new GameDataException($"Area mobile {Id} has a blank shop id.");

		if (LootOverride is not null)
		{
			foreach (var loot in LootOverride)
			{
				if (loot is null)
					throw new GameDataException($"Area mobile {Id} has a null loot entry.");

				loot.Validate();
			}
		}
	}
}
