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
			InvalidateStats();
		}
	}

	private PlayerClass _class = new();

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

	/// <summary>Natural hit points for the player's class and level.</summary>
	[JsonIgnore]
	public override int NaturalHitpoints =>
		Class.StartingHitpoints + Class.HitpointsPerLevel * (Level - 1);

	/// <summary>Natural mana for the player's class and level.</summary>
	[JsonIgnore]
	public override int NaturalMana =>
		Class.StartingMana + Class.ManaPerLevel * (Level - 1);

	/// <summary>Natural movement points for the player's class and level.</summary>
	[JsonIgnore]
	public override int NaturalMoves =>
		Class.StartingMoves + Class.MovesPerLevel * (Level - 1);

	/// <summary>The text shown for this player in the room view.</summary>
	public override string GetRoomDescription() => $"{Name} is here.";

	protected override CreatureStats CreateStats()
	{
		var bonusHitpoints = CreatureStats.SumWornAffects(Equipment, ModifierType.Hitpoints);
		var bonusMana = CreatureStats.SumWornAffects(Equipment, ModifierType.Mana);
		var bonusMoves = CreatureStats.SumWornAffects(Equipment, ModifierType.Moves);
		var armorClass = CreatureStats.SumWornAffects(Equipment, ModifierType.ArmorClass);
		var damageReduction = CreatureStats.SumWornAffects(Equipment, ModifierType.DamageReduction);

		return new CreatureStats(
			NaturalHitpoints + bonusHitpoints,
			NaturalMana + bonusMana,
			NaturalMoves + bonusMoves,
			armorClass,
			damageReduction,
			BuildAttacks());
	}

	/// <summary>Turns the worn weapon into the player's attack, if any.</summary>
	private IReadOnlyList<Attack> BuildAttacks()
	{
		if (Equipment.Weapon?.Definition is not { DamageRange: { } damage, AttackType: { } attackType } weapon)
			return Array.Empty<Attack>();

		return new[]
		{
			new Attack
			{
				AttackType = attackType,
				AttackBonus = weapon.WornAffects.GetValueOrDefault(ModifierType.AttackBonus),
				MinimumDamage = damage.Min,
				MaximumDamage = damage.Max + weapon.WornAffects.GetValueOrDefault(ModifierType.Damage),
			},
		};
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
	}
}
