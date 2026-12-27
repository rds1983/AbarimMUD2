namespace AbarimMUD.Model;

/// <summary>
/// The single source of truth for regeneration rates: a percentage of a creature's natural
/// attribute plus a flat amount, per minute, scaled by the peace multiplier when the
/// creature is not fighting.
/// </summary>
public static class Regeneration
{
	/// <summary>
	/// The multiplier that currently applies to a creature: <c>1</c> while it is fighting,
	/// otherwise the configured <see cref="GameSettings.PeaceRegenMultiplier"/>.
	/// </summary>
	public static double Multiplier(Creature creature, GameSettings settings) =>
		creature.IsFighting ? 1.0 : settings.PeaceRegenMultiplier;

	/// <summary>
	/// How much of <paramref name="natural"/> regenerates per minute: its
	/// <paramref name="percentPerMinute"/> percent plus the flat
	/// <paramref name="absolutePerMinute"/>, scaled by <paramref name="multiplier"/>, then
	/// plus <paramref name="absoluteAfterPeacePerMinute"/> unaffected by the multiplier.
	/// </summary>
	public static double PerMinute(
		int natural,
		int percentPerMinute,
		int absolutePerMinute,
		int absoluteAfterPeacePerMinute,
		double multiplier) =>
		(natural * percentPerMinute / 100.0 + absolutePerMinute) * multiplier
		+ absoluteAfterPeacePerMinute;

	/// <summary>The per-minute rate split into per-second increments.</summary>
	public static double PerSecond(
		int natural,
		int percentPerMinute,
		int absolutePerMinute,
		int absoluteAfterPeacePerMinute,
		double multiplier) =>
		PerMinute(
			natural,
			percentPerMinute,
			absolutePerMinute,
			absoluteAfterPeacePerMinute,
			multiplier) / 60.0;
}
