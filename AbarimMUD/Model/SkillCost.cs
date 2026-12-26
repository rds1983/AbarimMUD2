using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// The gold cost of training when the player has spent a given total number of skill points.
/// Stored as an entry in <c>Data/skillCosts.json</c>.
/// </summary>
public sealed class SkillCost
{
	public int PointsSpent { get; set; }

	/// <summary>Gold required for the training, stored as a 64-bit integer.</summary>
	public long Gold { get; set; }

	public void Validate()
	{
		if (PointsSpent < 0)
			throw new GameDataException(
				$"Skill cost points spent must be non-negative but was {PointsSpent}.");

		if (Gold < 0)
			throw new GameDataException(
				$"Skill cost for {PointsSpent} spent points gold must be non-negative but was {Gold}.");
	}
}
