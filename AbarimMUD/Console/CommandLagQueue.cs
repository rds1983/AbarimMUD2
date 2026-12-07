namespace AbarimMUD.Console;

/// <summary>
/// Holds a session's commands during a cooldown. While locked, submitted commands are queued
/// instead of run; once the lag expires they run in order. A queued command that starts
/// another lag leaves the rest queued until that one ends too.
/// </summary>
public sealed class CommandLagQueue
{
	private readonly Queue<string> _pending = new();
	private readonly TimeProvider _time;
	private DateTimeOffset _lockedUntil;

	public CommandLagQueue(TimeProvider? time = null) => _time = time ?? TimeProvider.System;

	/// <summary>True while commands are held.</summary>
	public bool IsLocked => _time.GetUtcNow() < _lockedUntil;

	/// <summary>Number of commands waiting to run.</summary>
	public int PendingCount => _pending.Count;

	/// <summary>Holds commands for <paramref name="duration"/> from now.</summary>
	public void Delay(TimeSpan duration)
	{
		if (duration <= TimeSpan.Zero)
			return;

		_lockedUntil = _time.GetUtcNow() + duration;
	}

	/// <summary>
	/// Runs <paramref name="command"/> now, or queues it when locked. Returns true when it
	/// ran immediately.
	/// </summary>
	public bool Submit(string command, Action<string> execute)
	{
		ArgumentNullException.ThrowIfNull(execute);

		if (IsLocked)
		{
			_pending.Enqueue(command);
			return false;
		}

		execute(command);
		return true;
	}

	/// <summary>
	/// Runs queued commands in order until the queue is empty or a command starts another
	/// lag. Returns true when at least one command ran.
	/// </summary>
	public bool RunPending(Action<string> execute)
	{
		ArgumentNullException.ThrowIfNull(execute);

		var ran = false;
		while (!IsLocked && _pending.Count > 0)
		{
			execute(_pending.Dequeue());
			ran = true;
		}

		return ran;
	}

	/// <summary>Drops any queued commands and ends the lock.</summary>
	public void Clear()
	{
		_pending.Clear();
		_lockedUntil = default;
	}
}
