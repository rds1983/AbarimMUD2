using AbarimMUD.Model;

namespace AbarimMUD.Activities;

/// <summary>
/// Regenerates every creature in the world once a second. Each creature recovers a
/// percentage of its <em>natural</em> hit points, mana and moves plus a flat amount, per
/// minute, applied as a fraction each second, so equipment or spell boosts never change how
/// fast it recovers. The per-minute percentage and flat amounts (configured base plus skill
/// and gear modifiers) live in <see cref="CreatureStats"/>. A creature that is not fighting
/// regenerates faster by <see cref="GameSettings.PeaceRegenMultiplier"/>.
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
			var multiplier = Regeneration.Multiplier(creature, settings);
			var stats = creature.CreatureStats;

			creature.Regenerate(
				Regeneration.PerSecond(
					creature.NaturalHitpoints,
					stats.HitpointsRegenPercent,
					stats.HitpointsRegenAbsolute,
					multiplier),
				Regeneration.PerSecond(
					creature.NaturalMana,
					stats.ManaRegenPercent,
					stats.ManaRegenAbsolute,
					multiplier),
				Regeneration.PerSecond(
					creature.NaturalMoves,
					stats.MovesRegenPercent,
					stats.MovesRegenAbsolute,
					multiplier));
		}
	}
}
