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
		var now = DateTime.UtcNow;

		foreach (var creature in game.AllCreatures)
		{
			var multiplier = Regeneration.Multiplier(creature, settings);
			var stats = creature.CreatureStats;

			creature.Regenerate(
				Regeneration.PerSecond(
					stats.NaturalHitpoints,
					stats.HitpointsRegenPercent,
					stats.HitpointsRegenAbsolute,
					stats.HitpointsRegenAbsolute2,
					multiplier),
				Regeneration.PerSecond(
					stats.NaturalMana,
					stats.ManaRegenPercent,
					stats.ManaRegenAbsolute,
					stats.ManaRegenAbsolute2,
					multiplier),
				Regeneration.PerSecond(
					stats.NaturalMoves,
					stats.MovesRegenPercent,
					stats.MovesRegenAbsolute,
					stats.MovesRegenAbsolute2,
					multiplier));

			ExpireTemporaryAffects(creature, now);
		}
	}

	private static void ExpireTemporaryAffects(Creature creature, DateTime now)
	{
		List<string>? expired = null;

		foreach (var (key, temporaryAffect) in creature.TemporaryAffects)
		{
			var abilityPower = temporaryAffect.AbilityPower;
			var ability = abilityPower.Ability;
			var affects = ability.Affects;
			if (affects is null)
				continue;

			var elapsed = (now - temporaryAffect.Started).TotalSeconds;
			if (affects.DurationInSeconds > 2 * 60
				&& affects.DurationInSeconds - elapsed <= 60
				&& !temporaryAffect.WarnedAboutToExpire)
			{
				SendToCreature(creature, $"'{ability.Name}' is about to expire.");
				temporaryAffect.WarnedAboutToExpire = true;
			}

			if (elapsed >= affects.DurationInSeconds)
			{
				expired ??= new List<string>();
				expired.Add(key);
				SendToCreature(
					creature,
					string.IsNullOrWhiteSpace(ability.DeactivatedToUser)
						? $"'{ability.Name}' wears off."
						: ability.DeactivatedToUser);
			}
		}

		if (expired is null)
			return;

		foreach (var key in expired)
			creature.RemoveTemporaryAffect(key);
	}

	private static void SendToCreature(Creature creature, string line)
	{
		if (creature is Player { Session: { } session })
			session.SendExternal(line);
	}
}
