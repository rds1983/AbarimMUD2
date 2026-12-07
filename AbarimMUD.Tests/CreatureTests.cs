using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class CreatureTests
{
	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static Player CreatePlayer(Room room)
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.MoveTo(room);
		return player;
	}

	private static MobileInstance CreateWolf(Room room) => new(
		new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Level = 3,
			Hitpoints = 25,
			Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
		},
		room);

	[Fact]
	public void Player_And_MobileInstance_ShareTheCreatureBase()
	{
		var room = CreateRoom(1, "Meadow");

		Assert.IsAssignableFrom<Creature>(CreatePlayer(room));
		Assert.IsAssignableFrom<Creature>(CreateWolf(room));
	}

	[Fact]
	public void Creature_StartsInItsRoom()
	{
		var room = CreateRoom(1, "Meadow");

		Assert.Same(room, CreatePlayer(room).CurrentRoom);
		Assert.Same(room, CreateWolf(room).CurrentRoom);
	}

	[Fact]
	public void MoveTo_ChangesRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		Creature creature = CreatePlayer(meadow);

		creature.MoveTo(forest);

		Assert.Same(forest, creature.CurrentRoom);
	}

	[Fact]
	public void TryMove_FollowsAnExit()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		meadow.Exits[Direction.East] = new Room { Id = 2 };
		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { meadow, forest },
			},
		});
		var creature = CreateWolf(meadow);

		Assert.True(creature.TryMove(world, Direction.East));
		Assert.Same(forest, creature.CurrentRoom);
	}

	[Fact]
	public void TryMove_LeavesCreatureWhenNoExit()
	{
		var meadow = CreateRoom(1, "Meadow");
		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { meadow },
			},
		});
		var creature = CreatePlayer(meadow);

		Assert.False(creature.TryMove(world, Direction.North));
		Assert.Same(meadow, creature.CurrentRoom);
	}

	[Fact]
	public void Name_ComesFromTheUnderlyingCreature()
	{
		var room = CreateRoom(1, "Meadow");

		Assert.Equal("Aragorn", CreatePlayer(room).Name);
		Assert.Equal("a gray wolf", CreateWolf(room).Name);
	}

	[Fact]
	public void MatchesKeyword_DiffersPerSubtype()
	{
		var room = CreateRoom(1, "Meadow");
		Creature player = CreatePlayer(room);
		Creature wolf = CreateWolf(room);

		Assert.True(player.MatchesKeyword("aragorn"));
		Assert.True(player.MatchesKeyword("  ARAGORN  "));
		Assert.False(player.MatchesKeyword("wolf"));

		Assert.True(wolf.MatchesKeyword("wolf"));
		Assert.False(wolf.MatchesKeyword("aragorn"));
		Assert.False(wolf.MatchesKeyword(""));
	}

	[Fact]
	public void MatchesKeyword_AcceptsAPrefix()
	{
		var room = CreateRoom(1, "Meadow");
		Creature guard = new MobileInstance(
			new Mobile
			{
				Id = "guard",
				ShortName = "a city guard",
				Description = "A guard.",
				Keywords = { "guard" },
				Level = 1,
				Hitpoints = 10,
				Attacks = { new Attack { AttackType = AttackType.Hit, MaximumDamage = 2 } },
			},
			room);

		Assert.True(guard.MatchesKeyword("g"));
		Assert.True(guard.MatchesKeyword("gu"));
		Assert.True(guard.MatchesKeyword("gua"));
		Assert.True(guard.MatchesKeyword("guard"));
		Assert.False(guard.MatchesKeyword("uard"));

		Creature player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.MoveTo(room);

		Assert.True(player.MatchesKeyword("ar"));
		Assert.True(player.MatchesKeyword("arag"));
		Assert.False(player.MatchesKeyword("ragorn"));
	}

	[Fact]
	public void LookDescription_IsThePlayersOrMobilesDescription()
	{
		var room = CreateRoom(1, "Meadow");
		var described = new Player { Name = "Aragorn", Account = new Account { Name = "acct" }, Description = "A ranger." };
		described.MoveTo(room);
		var bare = CreatePlayer(room);

		Assert.Equal("A ranger.", described.LookDescription);
		Assert.Null(bare.LookDescription);
		Assert.Equal("A wolf.", CreateWolf(room).LookDescription);
	}

	[Theory]
	[InlineData(1.00, "in excellent condition")]
	[InlineData(0.80, "scratched")]
	[InlineData(0.60, "wounded")]
	[InlineData(0.30, "badly wounded")]
	[InlineData(0.05, "near death")]
	public void HealthDescription_ReflectsCurrentHitpoints(double fraction, string expected)
	{
		var wolf = CreateWolf(CreateRoom(1, "Meadow"));
		wolf.RestoreAll();
		wolf.TakeDamage((int)(wolf.CurrentHitpoints * (1 - fraction)));

		Assert.Equal(expected, wolf.HealthDescription);
	}

	[Fact]
	public void HealthDescription_DeadWhenOutOfHitpoints()
	{
		var wolf = CreateWolf(CreateRoom(1, "Meadow"));
		wolf.RestoreAll();
		wolf.TakeDamage(wolf.CurrentHitpoints);

		Assert.Equal("dead", wolf.HealthDescription);
	}
}
