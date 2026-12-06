namespace AbarimMUD.Model;

/// <summary>
/// A live mobile in the world. It pairs a <see cref="Model.Mobile"/> definition with the
/// room it currently occupies and its current hit points, so it can move between rooms
/// while the game runs.
/// </summary>
public sealed class MobileInstance : Creature
{
	public MobileInstance(Mobile definition, Room currentRoom)
		: base(currentRoom)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
		Hitpoints = definition.Hitpoints;
	}

	/// <summary>The mobile definition this instance was spawned from.</summary>
	public Mobile Definition { get; }

	public override string Name => Definition.ShortName;

	/// <summary>Remaining hit points, starting at the definition's maximum.</summary>
	public int Hitpoints { get; private set; }

	public bool IsAlive => Hitpoints > 0;

	/// <summary>The text shown for this mobile in the room view.</summary>
	public override string GetRoomDescription() => Definition.GetRoomDescription();
}
