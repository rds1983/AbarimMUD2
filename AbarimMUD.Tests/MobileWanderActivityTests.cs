using AbarimMUD.Activities;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class MobileWanderActivityTests
{
	private sealed class SequenceRandom : Random
	{
		private readonly Queue<int> _values;

		public SequenceRandom(params int[] values)
		{
			_values = new Queue<int>(values);
		}

		public override int Next(int maxValue) =>
			_values.Count > 0 && maxValue > 0 ? _values.Dequeue() % maxValue : 0;
	}

	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static Mobile CreateMobile(string id = "grayWolf", MobileFlags flags = MobileFlags.None) => new()
	{
		Id = id,
		ShortName = id,
		Description = "A mobile.",
		Keywords = { id },
		Level = 1,
		Hitpoints = 10,
		Flags = flags,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static Area CreateArea(int from, int to, params Room[] rooms) => new()
	{
		Name = $"Area {from}",
		Description = "Desc",
		IdRange = new IdRange(from, to),
		RepopPeriodMinutes = 5,
		Rooms = rooms.ToList(),
	};

	private static Game CreateGame(
		Area[] areas,
		Mobile[] mobiles,
		int wanderChance = 100)
	{
		var game = new Game(
			new World(areas),
			new GameSettings
			{
				StartingRoom = new Room { Id = areas[0].Rooms[0].Id },
				NpcWanderChance = wanderChance,
			},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;
		return game;
	}

	[Fact]
	public void Period_IsThirtySeconds()
	{
		Assert.Equal(TimeSpan.FromSeconds(30), new MobileWanderActivity().Period);
	}

	[Fact]
	public void ActivityScheduler_IncludesMobileWanderActivity()
	{
		var scheduler = new ActivityScheduler();

		Assert.Contains(scheduler.Activities, activity => activity is MobileWanderActivity);
	}

	[Fact]
	public void Run_MovesAnIdleMobileWithinItsArea()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateArea(1, 10, meadow, forest);
		var game = CreateGame(new[] { area }, new[] { CreateMobile() });
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileWanderActivity(new SequenceRandom(0, 0)).Run();

		Assert.Same(forest, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_LeavesSentinelMobileInPlace()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		var guard = CreateMobile("cityGuard");
		var area = CreateArea(1, 10, meadow, forest);
		area.Mobiles.Add(new AreaMobile
		{
			Id = 7,
			Mobile = guard,
			FlagsOverride = MobileFlags.Sentinel,
		});
		meadow.AddAreaMobileSpawn(7);
		var game = CreateGame(new[] { area }, new[] { guard });
		game.RespawnAreas();
		var instance = Assert.Single(game.MobileInstances);
		Assert.Equal(MobileFlags.Sentinel, instance.Definition.Flags);

		new MobileWanderActivity(new SequenceRandom(0, 0)).Run();

		Assert.Same(meadow, instance.CurrentRoom);
	}

	[Fact]
	public void Run_LeavesFightingMobileInPlace()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		meadow.AddMobileSpawn("cityGuard");
		var area = CreateArea(1, 10, meadow, forest);
		var game = CreateGame(
			new[] { area },
			new[] { CreateMobile("grayWolf"), CreateMobile("cityGuard") });
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances, m => m.Name == "grayWolf");
		var guard = Assert.Single(game.MobileInstances, m => m.Name == "cityGuard");
		game.StartFight(wolf, guard);

		new MobileWanderActivity(new SequenceRandom(0, 0)).Run();

		Assert.Same(meadow, wolf.CurrentRoom);
		Assert.Same(meadow, guard.CurrentRoom);
	}

	[Fact]
	public void Run_DoesNotCrossIntoAnotherArea()
	{
		var meadow = CreateRoom(1, "Meadow");
		meadow.Exits[Direction.North] = new Room { Id = 11 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateArea(1, 10, meadow);
		var other = CreateArea(11, 20, CreateRoom(11, "Elsewhere"));
		var game = CreateGame(new[] { area, other }, new[] { CreateMobile() });
		game.RespawnArea(area);
		var wolf = Assert.Single(game.MobileInstances);

		new MobileWanderActivity(new SequenceRandom(0, 0)).Run();

		Assert.Same(meadow, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_ObeysWanderChance()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateArea(1, 10, meadow, forest);
		var game = CreateGame(new[] { area }, new[] { CreateMobile() }, wanderChance: 15);
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileWanderActivity(new SequenceRandom(99, 0)).Run();

		Assert.Same(meadow, wolf.CurrentRoom);
	}

	[Fact]
	public void Run_SkipsWhenWanderChanceIsZero()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.North] = new Room { Id = 2 };
		meadow.AddMobileSpawn("grayWolf");
		var area = CreateArea(1, 10, meadow, forest);
		var game = CreateGame(new[] { area }, new[] { CreateMobile() }, wanderChance: 0);
		game.RespawnAreas();
		var wolf = Assert.Single(game.MobileInstances);

		new MobileWanderActivity(new SequenceRandom(0, 0)).Run();

		Assert.Same(meadow, wolf.CurrentRoom);
	}
}
