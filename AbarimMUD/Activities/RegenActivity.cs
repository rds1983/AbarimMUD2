using AbarimMUD.Model;

namespace AbarimMUD.Activities;

/// <summary>
/// Regenerates every creature in the world once a second. Each creature recovers a
/// percentage of its <em>natural</em> hit points, mana and moves per minute (separate
/// settings per attribute), applied as a fraction each second, so equipment or spell
/// boosts never change how fast it recovers. A creature that is not fighting regenerates
/// faster by <see cref="GameSettings.PeaceRegenMultiplier"/>.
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

			var multiplier = Regeneration.Multiplier(creature, settings);

			creature.Regenerate(
				Regeneration.PerSecond(creature.NaturalHitpoints, settings.HitpointsRegenPercentPerMinute, multiplier),
				Regeneration.PerSecond(creature.NaturalMana, settings.ManaRegenPercentPerMinute, multiplier),
				Regeneration.PerSecond(creature.NaturalMoves, settings.MovesRegenPercentPerMinute, multiplier));
		}
	}
}
