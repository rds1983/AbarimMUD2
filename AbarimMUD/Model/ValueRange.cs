namespace AbarimMUD.Model;

/// <summary>
/// An inclusive numeric range, for example an item's damage. <see cref="Min"/> is the lower
/// bound and <see cref="Max"/> the upper.
/// </summary>
public readonly record struct ValueRange(int Min, int Max)
{
	public bool Contains(int value) => value >= Min && value <= Max;

	/// <summary>True when the bounds are ordered and non-negative.</summary>
	public bool IsValid => Min >= 0 && Max >= Min;
}
