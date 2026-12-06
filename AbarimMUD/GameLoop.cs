using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using AbarimMUD.Model;
using AbarimMUD.Activities;

namespace AbarimMUD;

/// <summary>
/// The single thread that owns all game state. Player commands and other game-logic
/// callbacks are queued here and executed one at a time, in order, with plain synchronous
/// calls. Player socket I/O (reading commands, writing output) stays on the thread pool and
/// only ever hands work to this loop.
/// </summary>
/// <remarks>
/// The loop owns the game's activities and pumps them itself: when the queue is idle it
/// sleeps until either an item arrives or the next activity is due, so no separate timer
/// thread exists.
/// </remarks>
public sealed class GameLoop : IDisposable
{
	private static readonly TimeSpan MaxIdleWait = TimeSpan.FromSeconds(1);

	private readonly BlockingCollection<Action> _queue = new();
	private readonly IReadOnlyList<BaseActivity> _activities;
	private readonly Action<Exception>? _onError;
	private readonly Thread _thread;

	/// <summary>
	/// Creates the loop and its activities from <paramref name="game"/>. The loop becomes
	/// the single owner of the game's mutable state.
	/// </summary>
	public GameLoop(Game game, Action<Exception>? onError = null, string name = "GameLoop")
		: this(CreateDefaultActivities(game), onError, name)
	{
	}

	private GameLoop(
		IReadOnlyList<BaseActivity> activities,
		Action<Exception>? onError,
		string name)
	{
		_activities = activities;
		_onError = onError;
		_thread = new Thread(Run)
		{
			Name = name,
			IsBackground = true,
		};
		_thread.Start();
	}

	/// <summary>The activities the loop runs, in creation order.</summary>
	public IReadOnlyList<BaseActivity> Activities => _activities;

	/// <summary>Builds the game's activity set. New activities are added here.</summary>
	private static IReadOnlyList<BaseActivity> CreateDefaultActivities(Game game)
	{
		BaseActivity[] activities =
		{
			new RespawnActivity(game),
		};

		return activities.Where(a => a.Enabled).ToList();
	}

	/// <summary>True when the calling code is running on the game loop thread.</summary>
	public bool IsCurrentThread => Thread.CurrentThread == _thread;

	/// <summary>
	/// Queues <paramref name="action"/> to run on the loop and returns immediately. Returns
	/// false when the loop has already stopped.
	/// </summary>
	public bool Post(Action action)
	{
		ArgumentNullException.ThrowIfNull(action);

		if (_queue.IsAddingCompleted)
			return false;

		try
		{
			_queue.Add(action);
			return true;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	/// <summary>
	/// Queues <paramref name="action"/> and blocks until it has run on the loop. Runs
	/// inline when already on the loop thread. Exceptions are rethrown on the caller.
	/// </summary>
	public void Invoke(Action action)
	{
		ArgumentNullException.ThrowIfNull(action);

		if (IsCurrentThread)
		{
			action();
			return;
		}

		ExceptionDispatchInfo? error = null;
		using var done = new ManualResetEventSlim();

		if (!Post(() =>
			{
				try
				{
					action();
				}
				catch (Exception ex)
				{
					error = ExceptionDispatchInfo.Capture(ex);
				}
				finally
				{
					done.Set();
				}
			}))
		{
			throw new InvalidOperationException("The game loop has stopped.");
		}

		done.Wait();
		error?.Throw();
	}

	/// <summary>Typed counterpart of <see cref="Invoke(Action)"/>.</summary>
	public T Invoke<T>(Func<T> func)
	{
		ArgumentNullException.ThrowIfNull(func);

		T result = default!;
		Invoke(() => { result = func(); });
		return result;
	}

	/// <summary>
	/// Runs <paramref name="func"/> on the loop and returns a task completed when it
	/// finishes. The action is a plain synchronous call; this overload only exists so an
	/// asynchronous caller (a session) can await the loop without blocking it.
	/// </summary>
	public Task InvokeAsync(Action action, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(action);

		var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

		if (!Post(() =>
			{
				try
				{
					action();
					completion.SetResult();
				}
				catch (Exception ex)
				{
					completion.SetException(ex);
				}
			}))
		{
			completion.SetException(new InvalidOperationException("The game loop has stopped."));
		}

		return cancellationToken.CanBeCanceled
			? completion.Task.WaitAsync(cancellationToken)
			: completion.Task;
	}

	/// <summary>Typed counterpart of <see cref="InvokeAsync(Action, CancellationToken)"/>.</summary>
	public Task<T> InvokeAsync<T>(Func<T> func, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(func);

		var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

		if (!Post(() =>
			{
				try
				{
					completion.SetResult(func());
				}
				catch (Exception ex)
				{
					completion.SetException(ex);
				}
			}))
		{
			completion.SetException(new InvalidOperationException("The game loop has stopped."));
		}

		return cancellationToken.CanBeCanceled
			? completion.Task.WaitAsync(cancellationToken)
			: completion.Task;
	}

	private void Run()
	{
		var nextDue = _activities.ToDictionary(a => a, _ => DateTime.UtcNow);

		try
		{
			while (true)
			{
				RunDueActivities(nextDue);

				if (_queue.IsCompleted && _queue.Count == 0)
					break;

				bool taken;
				Action? action;
				try
				{
					taken = _queue.TryTake(out action, NextWait(nextDue));
				}
				catch (InvalidOperationException)
				{
					// Marked complete while empty.
					break;
				}

				if (taken && action is not null)
					RunSafely(action);
			}
		}
		catch (ObjectDisposedException)
		{
			// Shutting down.
		}
	}

	private void RunDueActivities(Dictionary<BaseActivity, DateTime> nextDue)
	{
		if (nextDue.Count == 0)
			return;

		var now = DateTime.UtcNow;

		foreach (var activity in _activities)
		{
			if (nextDue[activity] > now)
				continue;

			try
			{
				activity.RunActivity(now);
			}
			catch (Exception ex)
			{
				_onError?.Invoke(ex);
			}

			nextDue[activity] = now + activity.Period;
		}
	}

	private static TimeSpan NextWait(Dictionary<BaseActivity, DateTime> nextDue)
	{
		if (nextDue.Count == 0)
			return Timeout.InfiniteTimeSpan;

		var wait = nextDue.Values.Min() - DateTime.UtcNow;
		if (wait < TimeSpan.Zero)
			return TimeSpan.Zero;

		return wait > MaxIdleWait ? MaxIdleWait : wait;
	}

	private void RunSafely(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			_onError?.Invoke(ex);
		}
	}

	public void Dispose()
	{
		_queue.CompleteAdding();
		_thread.Join(TimeSpan.FromSeconds(5));
		_queue.Dispose();
	}
}
