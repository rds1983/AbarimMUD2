namespace AbarimMUD.Activities;

/// <summary>
/// Runs the game's activities. It has no thread of its own: the game server calls
/// <see cref="Tick"/> once per pulse, and any activity that is enabled and due runs
/// synchronously on that single thread.
/// </summary>
public sealed class ActivityScheduler
{
	private readonly List<BaseActivity> _activities = new();
	private readonly Action<Exception>? _onError;

	public ActivityScheduler(Action<Exception>? onError = null)
	{
		_onError = onError;
		_activities.Add(new RespawnActivity());
		_activities.Add(new RegenActivity());
		_activities.Add(new FightActivity());
		_activities.Add(new FightSkillActivity());
		_activities.Add(new MobileWanderActivity());
		_activities.Add(new MobileAggroActivity());
	}

	public IReadOnlyList<BaseActivity> Activities => _activities;

	public void AddActivity(BaseActivity activity)
	{
		ArgumentNullException.ThrowIfNull(activity);
		_activities.Add(activity);
	}

	/// <summary>Runs every enabled activity that is due.</summary>
	public void Tick()
	{
		var now = DateTime.UtcNow;

		foreach (var activity in _activities)
		{
			if (!activity.Enabled || !activity.IsDue(now))
				continue;

			try
			{
				activity.RunActivity(now);
			}
			catch (Exception ex)
			{
				_onError?.Invoke(ex);
			}
		}
	}
}
