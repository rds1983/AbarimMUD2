using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class CreatureTests
{
	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static PlayerInstance CreatePlayer(Room room) =>
		new(new Player { Name = "Aragorn", AccountName = "acct" }, room);

	private static MobileInstance CreateWolf(Room room) => new(
		new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Level = 3,
			Hitpoints = 25,
			Attacks = { new MobileAttack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
		},
		room);

	[Fact]
	public void PlayerInstance_And_MobileInstance_ShareTheCreatureBase()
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
		meadow.Exits[Direction.East] = 2;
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
}
