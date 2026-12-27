using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// The movement points needed to enter a room of a given type. Stored as an entry in
/// <c>Data/moveCosts.json</c>.
/// </summary>
public sealed class MoveCost
{
	public RoomType Type { get; set; }

	/// <summary>Movement points needed to move into a room of this type.</summary>
	public int Moves { get; set; }

	public void Validate()
	{
		if (!Enum.IsDefined(Type))
			throw new GameDataException($"Move cost has an invalid room type '{Type}'.");

		if (Moves < 1)
			throw new GameDataException(
				$"Move cost for room type '{Type}' moves must be positive but was {Moves}.");
	}
}
