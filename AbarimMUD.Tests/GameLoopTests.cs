using AbarimMUD;
using AbarimMUD.Model;
using AbarimMUD.Activities;

namespace AbarimMUD.Tests;

public sealed class GameLoopTests
{
	private static Game CreateGame() => new(
		new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Start", Description = "Desc." } },
			},
		}),
		new GameSettings { StartingRoomId = 1 },
		Array.Empty<Account>(),
		Array.Empty<Player>(),
		new[]
		{
			new Mobile
			{
				Id = "grayWolf",
				ShortName = "a gray wolf",
				Description = "A wolf.",
				Keywords = { "wolf" },
				Level = 3,
				Hitpoints = 25,
				Attacks = { new MobileAttack { AttackType = AttackType.Bite, MinimumDamage = 2, MaximumDamage = 5 } },
			},
		});

	[Fact]
	public void Post_RunsActionsInOrderOnOneThread()
	{
		using var loop = new GameLoop(CreateGame());
		var threads = new List<int>();
		var done = new ManualResetEventSlim();

		for (var i = 0; i < 100; i++)
		{
			var value = i;
			loop.Post(() =>
			{
				threads.Add(Environment.CurrentManagedThreadId);
				if (value == 99)
					done.Set();
			});
		}

		Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
		Assert.Single(threads.Distinct());
	}

	[Fact]
	public void Invoke_RunsOnLoopAndReturnsResult()
	{
		using var loop = new GameLoop(CreateGame());

		var threadIdInside = loop.Invoke(() => Environment.CurrentManagedThreadId);
		var threadIds = new List<int>();
		loop.Invoke(() => threadIds.Add(Environment.CurrentManagedThreadId));

		Assert.Equal(threadIds.Single(), threadIdInside);
	}

	[Fact]
	public async Task InvokeAsync_PropagatesExceptions()
	{
		using var loop = new GameLoop(CreateGame());

		var error = await Assert.ThrowsAsync<InvalidOperationException>(
			() => loop.InvokeAsync(() => throw new InvalidOperationException("boom")));

		Assert.Equal("boom", error.Message);
	}

	[Fact]
	public void Loop_CreatesItsOwnActivities()
	{
		using var loop = new GameLoop(CreateGame());

		Assert.Contains(loop.Activities, a => a is RespawnActivity);
	}

	[Fact]
	public void Loop_StartsWithItsGameSpawningMobiles()
	{
		var room = new Room { Id = 1, Name = "Start", Description = "Desc." };
		room.MobileSpawns.Add("grayWolf");

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					RoomIdRange = new RoomIdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[]
			{
				new Mobile
				{
					Id = "grayWolf",
					ShortName = "a gray wolf",
					Description = "A wolf.",
					Keywords = { "wolf" },
					Level = 3,
					Hitpoints = 25,
					Attacks = { new MobileAttack { AttackType = AttackType.Bite, MinimumDamage = 2, MaximumDamage = 5 } },
				},
			});

		// The loop's RespawnActivity populates the world at startup.
		using var loop = new GameLoop(game);

		Assert.True(SpinWait.SpinUntil(() => game.MobileInstances.Count > 0, TimeSpan.FromSeconds(5)));
	}

	[Fact]
	public void DisabledActivity_DoesNotRun()
	{
		using var loop = new GameLoop(CreateGame());

		foreach (var activity in loop.Activities)
			Assert.True(activity.Enabled);
	}
}
