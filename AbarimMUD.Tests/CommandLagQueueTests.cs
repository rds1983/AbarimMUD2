using AbarimMUD.Console;

namespace AbarimMUD.Tests;

public sealed class CommandLagQueueTests
{
	private sealed class FakeTimeProvider : TimeProvider
	{
		private DateTimeOffset _now;

		public FakeTimeProvider(DateTimeOffset now) => _now = now;

		public override DateTimeOffset GetUtcNow() => _now;

		public void Advance(TimeSpan by) => _now += by;
	}

	private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	[Fact]
	public void Submit_RunsImmediatelyWhenNotLocked()
	{
		var queue = new CommandLagQueue(new FakeTimeProvider(Start));
		var ran = new List<string>();

		Assert.True(queue.Submit("look", ran.Add));
		Assert.Equal(new[] { "look" }, ran);
	}

	[Fact]
	public void Submit_QueuesWhileLockedAndRunsAfterTheLag()
	{
		var time = new FakeTimeProvider(Start);
		var queue = new CommandLagQueue(time);
		var ran = new List<string>();

		queue.Delay(TimeSpan.FromSeconds(3));
		Assert.True(queue.IsLocked);

		Assert.False(queue.Submit("look", ran.Add));
		Assert.False(queue.Submit("score", ran.Add));
		Assert.Equal(2, queue.PendingCount);
		Assert.Empty(ran);

		// Still locked: nothing runs.
		Assert.False(queue.RunPending(ran.Add));
		Assert.Empty(ran);

		time.Advance(TimeSpan.FromSeconds(3));
		Assert.True(queue.RunPending(ran.Add));
		Assert.Equal(new[] { "look", "score" }, ran);
		Assert.Equal(0, queue.PendingCount);
	}

	[Fact]
	public void QueuedCommandThatStartsANewLagHoldsTheRest()
	{
		var time = new FakeTimeProvider(Start);
		var queue = new CommandLagQueue(time);
		var ran = new List<string>();

		queue.Delay(TimeSpan.FromSeconds(3));
		queue.Submit("kick", _ => { });
		queue.Submit("look", _ => { });

		time.Advance(TimeSpan.FromSeconds(3));
		queue.RunPending(command =>
		{
			ran.Add(command);
			if (command == "kick")
				queue.Delay(TimeSpan.FromSeconds(3));
		});

		Assert.Equal(new[] { "kick" }, ran);
		Assert.Equal(1, queue.PendingCount);

		time.Advance(TimeSpan.FromSeconds(3));
		queue.RunPending(ran.Add);
		Assert.Equal(new[] { "kick", "look" }, ran);
	}

	[Fact]
	public void ZeroDelay_DoesNotLock()
	{
		var queue = new CommandLagQueue(new FakeTimeProvider(Start));

		queue.Delay(TimeSpan.Zero);

		Assert.False(queue.IsLocked);
	}
}
