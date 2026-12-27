using AbarimMUD.Model;
using AbarimMUD.Activities;

namespace AbarimMUD.Tests;

public sealed class RespawnActivityTests
{
	private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 3,
		Hitpoints = 25,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 2, MaximumDamage = 5 } },
	};

	private static Area CreateArea(int id, int repopMinutes, params string[] spawns)
	{
		var room = new Room { Id = id, Name = "Meadow", Description = "A meadow." };
		foreach (var spawn in spawns)
			room.AddMobileSpawn(spawn);

		return new Area
		{
			Name = $"Area {id}",
			Description = "Desc",
			IdRange = new IdRange(id, id + 49),
			RepopPeriodMinutes = repopMinutes,
			Rooms = { room },
		};
	}

	private static Game CreateGame(params Area[] areas)
	{
		var game = new Game(
			new World(areas),
			new GameSettings { StartingRoom = new Room { Id = areas[0].Rooms[0].Id  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		return game;
	}

	[Fact]
	public void Period_IsOneMinute()
	{
		var game = CreateGame(CreateArea(1, 5, "grayWolf"));

		Assert.Equal(TimeSpan.FromMinutes(1), new RespawnActivity().Period);
	}

	[Fact]
	public void Run_SpawnsMobilesOnFirstRun()
	{
		var game = CreateGame(CreateArea(1, 5, "grayWolf"));
		var now = Start;
		var activity = new RespawnActivity(() => now);

		activity.Run();

		Assert.Single(game.MobileInstances);
		Assert.Equal(now, game.World.Areas[0].LastRespawn);
	}

	[Fact]
	public void Run_DoesNotRespawnBeforeRepopPeriod()
	{
		var game = CreateGame(CreateArea(1, 5, "grayWolf"));
		var now = Start;
		var activity = new RespawnActivity(() => now);

		activity.Run();
		var wolf = Assert.Single(game.MobileInstances);
		game.RemoveMobile(wolf);

		now = Start.AddMinutes(4);
		activity.Run();

		Assert.Empty(game.MobileInstances);
	}

	[Fact]
	public void Run_RespawnsRemovedMobilesAfterRepopPeriod()
	{
		var game = CreateGame(CreateArea(1, 5, "grayWolf"));
		var now = Start;
		var activity = new RespawnActivity(() => now);

		activity.Run();
		game.RemoveMobile(Assert.Single(game.MobileInstances));

		now = Start.AddMinutes(5);
		activity.Run();

		Assert.Single(game.MobileInstances);
		Assert.Equal(now, game.World.Areas[0].LastRespawn);
	}

	[Fact]
	public void Run_KeepsAliveMobilesAcrossRepops()
	{
		var game = CreateGame(CreateArea(1, 5, "grayWolf"));
		var now = Start;
		var activity = new RespawnActivity(() => now);

		activity.Run();
		var wolf = Assert.Single(game.MobileInstances);

		now = Start.AddMinutes(5);
		activity.Run();

		Assert.Same(wolf, Assert.Single(game.MobileInstances));
	}

	[Fact]
	public void Run_HandlesAreasWithDifferentRepopPeriods()
	{
		var fast = CreateArea(1, 5, "grayWolf");
		var slow = CreateArea(51, 20, "grayWolf");
		var game = CreateGame(fast, slow);
		var now = Start;
		var activity = new RespawnActivity(() => now);

		activity.Run();
		var fastWolf = game.GetRoomMobiles(fast.Rooms[0]).Single();
		var slowWolf = game.GetRoomMobiles(slow.Rooms[0]).Single();
		game.RemoveMobile(fastWolf);
		game.RemoveMobile(slowWolf);

		now = Start.AddMinutes(5);
		activity.Run();

		Assert.Single(game.GetRoomMobiles(fast.Rooms[0]));
		Assert.Empty(game.GetRoomMobiles(slow.Rooms[0]));

		now = Start.AddMinutes(20);
		activity.Run();

		Assert.Single(game.GetRoomMobiles(slow.Rooms[0]));
	}

	[Fact]
	public void IsDue_IsTrueBeforeFirstRunAndAfterPeriod()
	{
		var site = new TestActivity(TimeSpan.FromMinutes(1));

		Assert.True(site.IsDue(Start));

		site.RunActivity(Start);
		Assert.False(site.IsDue(Start.AddSeconds(30)));
		Assert.True(site.IsDue(Start.AddMinutes(1)));
	}

	private sealed class TestActivity(TimeSpan period) : BaseActivity
	{
		public override TimeSpan Period { get; } = period;

		public int Runs { get; private set; }

		public override void Run() => Runs++;
	}
}
