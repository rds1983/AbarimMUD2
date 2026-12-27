namespace AbarimMUD.Model;

/// <summary>Random chance rules shared by activities, abilities and loot rolls.</summary>
public static class RandomRules
{
	/// <summary>
	/// Rolls 0–99 and returns true when the result is below <paramref name="percentage"/>.
	/// Zero percent never succeeds and 100 percent always succeeds.
	/// </summary>
	public static bool RollPercentage(int percentage)
	{
		if (percentage is < 0 or > 100)
			throw new ArgumentOutOfRangeException(
				nameof(percentage),
				$"Percentage must be between 0 and 100 but was {percentage}.");

		if (percentage == 0)
			return false;
		if (percentage == 100)
			return true;

		return Random.Shared.Next(100) < percentage;
	}
}
