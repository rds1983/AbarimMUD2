using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// The experience cost to advance to a level. Stored as an entry in
/// <c>Data/levelCosts.json</c> and subtracted from current experience when the level is gained.
/// </summary>
public sealed class LevelCost
{
	public int Level { get; set; }

	/// <summary>Experience cost for gaining this level, stored as a 64-bit integer.</summary>
	public long Experience { get; set; }

	public void Validate()
	{
		if (Level < 2)
			throw new GameDataException(
				$"Level cost level must be at least 2 but was {Level}.");

		if (Experience <= 0)
			throw new GameDataException(
				$"Level cost for level {Level} experience must be positive but was {Experience}.");
	}
}
