using System.Text.Json.Serialization;
using AbarimMUD.Combat;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// Something alive in the world — a player or a mobile. A creature owns the room it is in
/// and can move between rooms, so the same commands can be run for any creature. It also
/// owns its hit points, mana and movement points, so the same regeneration rules apply to
/// every creature.
/// </summary>
public abstract class Creature
{
	protected Creature(Room? currentRoom)
	{
		CurrentRoom = currentRoom;
	}

	/// <summary>A short name used in messages and lookups.</summary>
	public virtual string Name { get; set; } = string.Empty;

	/// <summary>True when <paramref name="keyword"/> refers to this creature.</summary>
	public abstract bool MatchesKeyword(string keyword);

	/// <summary>The words that refer to this creature (its keywords).</summary>
	public abstract IReadOnlyList<string> Keywords { get; }

	/// <summary>Description shown when the creature is examined; may be empty.</summary>
	public abstract string? LookDescription { get; }

	/// <summary>The room the creature is currently in, or <c>null</c> when it is not in the world.</summary>
	[JsonIgnore]
	public Room? CurrentRoom { get; private set; }

	/// <summary>True while the creature is in the world (its <see cref="CurrentRoom"/> is set).</summary>
	[JsonIgnore]
	public bool IsInWorld => CurrentRoom is not null;

	/// <summary>The text shown for this creature in the room view.</summary>
	public abstract string GetRoomDescription();

	/// <summary>What the creature is wearing and wielding.</summary>
	[JsonConverter(typeof(EquipmentJsonConverter))]
	public Equipment Equipment { get; set; } = new();

	/// <summary>What the creature is carrying.</summary>
	[JsonConverter(typeof(InventoryJsonConverter))]
	public Inventory Inventory { get; set; } = new();

	private CreatureStats? _creatureStats;

	private readonly Dictionary<string, TemporaryAffect> _temporaryAffects =
		new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Timed affects currently active on the creature, keyed by the ability id that granted
	/// them.
	/// </summary>
	[JsonIgnore]
	public IReadOnlyDictionary<string, TemporaryAffect> TemporaryAffects => _temporaryAffects;

	/// <summary>The fight this creature is currently in, or <c>null</c> when not fighting.</summary>
	[JsonIgnore]
	public Fight? ActiveFight { get; internal set; }

	/// <summary>True while this creature is in a fight (and so cannot, for example, move).</summary>
	[JsonIgnore]
	public bool IsFighting => ActiveFight is not null;

	/// <summary>
	/// The creature's derived combat stats, computed lazily from its base values and worn
	/// equipment. Call <see cref="InvalidateStats"/> whenever something that affects them
	/// changes (wearing or removing an item, gaining a level, ...).
	/// </summary>
	[JsonIgnore]
	public CreatureStats CreatureStats
	{
		get
		{
			_creatureStats ??= CreateStats();
			return _creatureStats;
		}
	}

	/// <summary>Discards the cached stats so the next read recomputes them.</summary>
	protected void InvalidateStats() => _creatureStats = null;

	/// <summary>Computes this creature's stats from its current state.</summary>
	protected abstract CreatureStats CreateStats();

	/// <summary>
	/// Applies <paramref name="abilityPower"/> as a temporary affect, replacing any existing
	/// affect from the same ability and invalidating cached stats.
	/// </summary>
	public void AddTemporaryAffect(AbilityPower abilityPower, DateTime? started = null)
	{
		ArgumentNullException.ThrowIfNull(abilityPower);

		if (abilityPower.Ability is null || string.IsNullOrWhiteSpace(abilityPower.Ability.Id))
			throw new ArgumentException("Ability power must reference an ability.", nameof(abilityPower));

		_temporaryAffects[abilityPower.Ability.Id] = new TemporaryAffect(abilityPower, started);
		InvalidateStats();
	}

	/// <summary>
	/// Removes the temporary affect granted by <paramref name="abilityId"/> and invalidates
	/// cached stats. Returns false when no such affect was active.
	/// </summary>
	public bool RemoveTemporaryAffect(string abilityId)
	{
		if (string.IsNullOrWhiteSpace(abilityId))
			return false;

		if (!_temporaryAffects.Remove(abilityId))
			return false;

		InvalidateStats();
		return true;
	}

	/// <summary>Sum of active temporary affects for <paramref name="modifier"/>.</summary>
	protected int SumTemporaryAffects(ModifierType modifier)
	{
		var total = 0;
		foreach (var temporaryAffect in _temporaryAffects.Values)
		{
			var abilityPower = temporaryAffect.AbilityPower;
			var affects = abilityPower.Ability.Affects;
			if (affects is not null
				&& affects.Values.TryGetValue(modifier, out var affect))
			{
				total += affect.Value ?? abilityPower.Power;
			}
		}

		return total;
	}

	/// <summary>The largest active temporary affect for <paramref name="modifier"/>.</summary>
	protected int MaxTemporaryAffects(ModifierType modifier)
	{
		var max = 0;
		foreach (var temporaryAffect in _temporaryAffects.Values)
		{
			var abilityPower = temporaryAffect.AbilityPower;
			var affects = abilityPower.Ability.Affects;
			if (affects is not null
				&& affects.Values.TryGetValue(modifier, out var affect))
			{
				max = Math.Max(max, affect.Value ?? abilityPower.Power);
			}
		}

		return max;
	}

	/// <summary>
	/// Wears <paramref name="item"/> in its slot and invalidates the cached stats.
	/// </summary>
	public void Equip(ItemInstance item)
	{
		ArgumentNullException.ThrowIfNull(item);

		Equipment.Equip(item);
		InvalidateStats();
	}

	/// <summary>
	/// Removes whatever is worn in <paramref name="slot"/> and invalidates the cached stats.
	/// Returns the removed item, or <c>null</c> when the slot was empty.
	/// </summary>
	public ItemInstance? Remove(ItemType slot)
	{
		var removed = Equipment.Get(slot);
		if (removed is null)
			return null;

		Equipment.Set(slot, null);
		InvalidateStats();
		return removed;
	}

	/// <summary>
	/// Places the creature in <paramref name="room"/>. Leaving a room drops the creature from
	/// any fight — it can no longer reach opponents in the room it left.
	/// </summary>
	public void MoveTo(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		if (ReferenceEquals(CurrentRoom, room))
			return;

		CurrentRoom = room;

		if (ActiveFight is not null)
			GameContext.Game.LeaveFight(this);
	}

	/// <summary>Takes the creature out of the world (for example on logout).</summary>
	public void LeaveWorld()
	{
		CurrentRoom = null;

		if (ActiveFight is not null)
			GameContext.Game.LeaveFight(this);
	}

	/// <summary>
	/// Moves the creature through an exit of its current room. Returns false and leaves it
	/// where it was when it is not in the world or the room has no exit in that direction.
	/// </summary>
	public bool TryMove(World world, Direction direction)
	{
		ArgumentNullException.ThrowIfNull(world);

		if (CurrentRoom is null || !CurrentRoom.Exits.TryGetValue(direction, out var target))
			return false;

		MoveTo(target);
		return true;
	}

	/// <summary>The effective maximum hit points (natural value plus worn effects).</summary>
	[JsonIgnore]
	public int MaxHitpoints => CreatureStats.MaxHitpoints;

	/// <summary>The effective maximum mana (natural value plus worn effects).</summary>
	[JsonIgnore]
	public int MaxMana => CreatureStats.MaxMana;

	/// <summary>The effective maximum movement points (natural value plus worn effects).</summary>
	[JsonIgnore]
	public int MaxMoves => CreatureStats.MaxMoves;

	/// <summary>Current hit points, starting at the maximum.</summary>
	[JsonIgnore]
	public int CurrentHitpoints { get; private set; }

	/// <summary>Current mana, starting at the maximum. Spent by abilities such as recall.</summary>
	[JsonIgnore]
	public int CurrentMana { get; private set; }

	/// <summary>Current movement points, starting at the maximum.</summary>
	[JsonIgnore]
	public int CurrentMoves { get; private set; }

	/// <summary>
	/// Fractional hit points regenerated but not yet a whole point, in the range [0, 1).
	/// </summary>
	[JsonIgnore]
	public float CurrentHitpointsFrac { get; private set; }

	/// <summary>Fractional mana regenerated but not yet a whole point, in [0, 1).</summary>
	[JsonIgnore]
	public float CurrentManaFrac { get; private set; }

	/// <summary>Fractional movement points regenerated but not yet a whole point, in [0, 1).</summary>
	[JsonIgnore]
	public float CurrentMovesFrac { get; private set; }

	[JsonIgnore]
	public bool IsAlive => CurrentHitpoints > 0;

	/// <summary>
	/// A short word for how healthy the creature is, from "unharmed" down to "near death",
	/// based on its current fraction of its maximum hit points.
	/// </summary>
	[JsonIgnore]
	public string HealthDescription
	{
		get
		{
			if (!IsAlive)
				return "dead";

			var max = MaxHitpoints;
			var fraction = max <= 0 ? 1.0 : (double)CurrentHitpoints / max;

			return fraction switch
			{
				>= 0.95 => "in excellent condition",
				>= 0.75 => "scratched",
				>= 0.5 => "wounded",
				>= 0.25 => "badly wounded",
				_ => "near death",
			};
		}
	}

	/// <summary>Fills hit points, mana and moves to their maximum and clears fractions.</summary>
	public void RestoreAll()
	{
		CurrentHitpoints = MaxHitpoints;
		CurrentMana = MaxMana;
		CurrentMoves = MaxMoves;
		CurrentHitpointsFrac = 0f;
		CurrentManaFrac = 0f;
		CurrentMovesFrac = 0f;
	}

	/// <summary>
	/// Reduces the creature's current hit points by <paramref name="amount"/>, never below
	/// zero. Hitting zero leaves the creature dead.
	/// </summary>
	public void TakeDamage(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Damage must be non-negative.");

		if (amount > 0 && this is Player player)
			player.InterruptAutoHeal("you took damage");

		CurrentHitpoints = Math.Max(0, CurrentHitpoints - amount);
		if (CurrentHitpoints == 0)
			CurrentHitpointsFrac = 0f;
	}

	/// <summary>
	/// Restores up to <paramref name="amount"/> hit points, never above the creature's maximum.
	/// </summary>
	public void Heal(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Healing must be non-negative.");

		CurrentHitpoints = Math.Min(MaxHitpoints, CurrentHitpoints + amount);
		if (CurrentHitpoints >= MaxHitpoints)
			CurrentHitpointsFrac = 0f;
	}

	/// <summary>
	/// Spends <paramref name="amount"/> mana, returning false and spending nothing when the
	/// creature does not have enough.
	/// </summary>
	public bool TrySpendMana(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Mana cost must be non-negative.");

		if (CurrentMana < amount)
			return false;

		CurrentMana -= amount;
		return true;
	}

	/// <summary>
	/// Spends <paramref name="amount"/> movement points, returning false and spending nothing
	/// when the creature does not have enough.
	/// </summary>
	public bool TrySpendMoves(int amount)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Movement cost must be non-negative.");

		if (CurrentMoves < amount)
			return false;

		CurrentMoves -= amount;
		return true;
	}

	/// <summary>
	/// Regenerates hit points, mana and moves by the given per-second amounts. Each amount
	/// accumulates as a fraction; once a whole point is reached it is moved into the real
	/// attribute, up to the effective maximum. A creature at zero hit points still regenerates
	/// and so recovers to life over time.
	/// </summary>
	public void Regenerate(double hitpointsPerSecond, double manaPerSecond, double movesPerSecond)
	{
		(CurrentHitpoints, CurrentHitpointsFrac) =
			Advance(CurrentHitpoints, CurrentHitpointsFrac, MaxHitpoints, hitpointsPerSecond);
		(CurrentMana, CurrentManaFrac) =
			Advance(CurrentMana, CurrentManaFrac, MaxMana, manaPerSecond);
		(CurrentMoves, CurrentMovesFrac) =
			Advance(CurrentMoves, CurrentMovesFrac, MaxMoves, movesPerSecond);
	}

	private static (int Value, float Fraction) Advance(
		int value,
		float fraction,
		int max,
		double amount)
	{
		if (amount <= 0 || value >= max)
			return (value, value >= max ? 0f : fraction);

		fraction += (float)amount;
		while (fraction >= 1f && value < max)
		{
			value++;
			fraction -= 1f;
		}

		if (value >= max)
			fraction = 0f;

		return (value, fraction);
	}
}
