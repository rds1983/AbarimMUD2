namespace AbarimMUD.Model;

/// <summary>
/// A live player in the world. It pairs a <see cref="Model.Player"/> with the room they
/// currently occupy, so other players present can be listed in the room view.
/// </summary>
public sealed class PlayerInstance : Creature
{
	public PlayerInstance(Player player, Room currentRoom)
		: base(currentRoom)
	{
		Player = player ?? throw new ArgumentNullException(nameof(player));
	}

	/// <summary>The player this instance represents.</summary>
	public Player Player { get; }

	public override string Name => Player.Name;

	/// <summary>Players are matched by the start of their name, ignoring case.</summary>
	public override bool MatchesKeyword(string keyword) =>
		!string.IsNullOrWhiteSpace(keyword)
		&& Player.Name.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase);

	/// <summary>A player is referred to simply by their name.</summary>
	public override IReadOnlyList<string> Keywords => new[] { Player.Name };

	/// <summary>The player's description, shown when they are examined.</summary>
	public override string? LookDescription => Player.Description;

	/// <summary>Maximum hit points for the player's class and level.</summary>
	public int MaxHitpoints =>
		Player.Class.StartingHitpoints + Player.Class.HitpointsPerLevel * (Player.Level - 1);

	/// <summary>Maximum mana for the player's class and level.</summary>
	public int MaxMana =>
		Player.Class.StartingMana + Player.Class.ManaPerLevel * (Player.Level - 1);

	/// <summary>Maximum movement points for the player's class and level.</summary>
	public int MaxMoves =>
		Player.Class.StartingMoves + Player.Class.MovesPerLevel * (Player.Level - 1);

	/// <summary>Current hit points, starting at the maximum.</summary>
	public int CurrentHitpoints { get; private set; }

	/// <summary>Current mana, starting at the maximum. Spent by abilities such as recall.</summary>
	public int CurrentMana { get; private set; }

	/// <summary>Current movement points, starting at the maximum.</summary>
	public int CurrentMoves { get; private set; }

	/// <summary>Fills hit points, mana and moves to their maximum for the player's level.</summary>
	public void RestoreAll()
	{
		CurrentHitpoints = MaxHitpoints;
		CurrentMana = MaxMana;
		CurrentMoves = MaxMoves;
	}

	/// <summary>
	/// Spends <paramref name="amount"/> mana, returning false and spending nothing when the
	/// player does not have enough.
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

	/// <summary>The text shown for this player in the room view.</summary>
	public override string GetRoomDescription() => $"{Player.Name} is here.";
}
