using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Activities;

/// <summary>
/// Advances every fight. Each fight waits <see cref="GameSettings.FightRoundSeconds"/> after
/// its last round (the initiation counts as the first round) and then runs a new round in the
/// prescribed order. A fight whose creatures can no longer fight is ended.
/// </summary>
public sealed class FightActivity : BaseActivity
{
	/// <summary>Checked once a second; each fight's own interval decides when it advances.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;
		var interval = TimeSpan.FromSeconds(game.Settings.FightRoundSeconds);
		var now = DateTime.UtcNow;

		foreach (var fight in game.Fights)
		{
			if (now - fight.LastRound < interval)
				continue;

			// A fight is over once one side is dead or has left the world; stop it.
			if (fight.IsOver || !fight.Attacker.IsInWorld || !fight.Target.IsInWorld)
			{
				game.EndFight(fight);
				continue;
			}

			fight.LastRound = now;

			var events = new List<FightEvent>();
			fight.RunRound(events.Add);
			FightNotifier.Deliver(fight, events);

			if (fight.IsOver)
				game.EndFight(fight);
		}
	}
}
