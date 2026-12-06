using AbarimMUD.Model;
using NLog;

namespace AbarimMUD.Activities;

/// <summary>
/// Restores the mobiles of every area whose repop period has elapsed. Only areas that are
/// due are checked, and within an area only the empty spawn slots are refilled, so mobiles
/// that are still alive are left alone.
/// </summary>
public sealed class RespawnActivity : BaseActivity
{
	private readonly Game _game;
	private readonly Func<DateTime> _clock;
	private readonly Logger _logger = LogManager.GetCurrentClassLogger();

	public RespawnActivity(Game game, Func<DateTime>? clock = null)
	{
		_game = game ?? throw new ArgumentNullException(nameof(game));
		_clock = clock ?? (() => DateTime.UtcNow);
	}

	/// <summary>Runs once a minute; area repop periods decide which areas are actually due.</summary>
	public override TimeSpan Period => TimeSpan.FromMinutes(1);

	public override void Run()
	{
		var now = _clock();

		foreach (var area in _game.World.Areas)
		{
			if (area.LastRespawn is not null && now - area.LastRespawn.Value < area.RepopPeriod)
				continue;

			var spawned = _game.RespawnArea(area, now);
			_logger.Info(
				"Respawned area '{Area}' ({Spawned} mobile(s) spawned).",
				area.Name,
				spawned.Count);
		}
	}
}
