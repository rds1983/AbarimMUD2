using AbarimMUD.Model;

namespace AbarimMUD.Activities;

/// <summary>
/// Regenerates every creature in the world once a second. Each creature recovers a
/// percentage of its <em>natural</em> hit points, mana and moves per minute (separate
/// settings per attribute), applied as a fraction each second, so equipment or spell
/// boosts never change how fast it recovers.
/// </summary>
public sealed class RegenActivity : BaseActivity
{
	/// <summary>Runs once a second.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;
		var settings = game.Settings;

		foreach (var creature in game.AllCreatures)
		{
			if (!creature.IsAlive)
				continue;

			creature.Regenerate(
				PerSecond(creature.NaturalHitpoints, settings.HitpointsRegenPercentPerMinute),
				PerSecond(creature.NaturalMana, settings.ManaRegenPercentPerMinute),
				PerSecond(creature.NaturalMoves, settings.MovesRegenPercentPerMinute));
		}
	}

	/// <summary>
	/// The amount regenerated each second: <paramref name="percent"/> percent of
	/// <paramref name="natural"/> per minute, divided by 60.
	/// </summary>
	private static double PerSecond(int natural, int percent) =>
		natural * percent / 100.0 / 60.0;
}
