namespace AbarimMUD.Model.Activities;

/// <summary>
/// A recurring background job run by the game server. Each activity runs once every
/// <see cref="Period"/>; <see cref="LastRun"/> records the last time it ran.
/// </summary>
public abstract class BaseActivity
{
	/// <summary>Whether the server should run this activity. Disabled activities are skipped.</summary>
	public bool Enabled { get; set; } = true;

	/// <summary>How often the activity runs.</summary>
	public abstract TimeSpan Period { get; }

	/// <summary>When the activity last ran, or <c>null</c> if it has never run.</summary>
	public DateTime? LastRun { get; set; }

	/// <summary>
	/// When the activity is next due, or <c>null</c> when it has never run and should run
	/// as soon as possible.
	/// </summary>
	public DateTime? NextDue => LastRun + Period;

	/// <summary>True when the activity has never run or its period has elapsed.</summary>
	public bool IsDue(DateTime now) => LastRun is null || now >= LastRun + Period;

	/// <summary>Runs the activity and records the run time.</summary>
	public void RunActivity(DateTime now)
	{
		Run();
		LastRun = now;
	}

	/// <summary>Does the activity's work.</summary>
	public abstract void Run();
}
