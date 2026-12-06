using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class MovementTests
{
	private static World CreateWorld() => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			RoomIdRange = new RoomIdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms =
			{
				new Room
				{
					Id = 1,
					Name = "Hall",
					Description = "Desc.",
					Exits = { [Direction.North] = new Room { Id = 2 } },
				},
				new Room { Id = 2, Name = "Chamber", Description = "Desc." },
			},
		},
	});

	[Fact]
	public void Move_FollowsExit()
	{
		var world = CreateWorld();
		var hall = world.GetRoom(1);

		var destination = Movement.Move(world, hall, Direction.North);

		Assert.Equal(2, destination.Id);
	}

	[Fact]
	public void Move_ThrowsWhenNoExit()
	{
		var world = CreateWorld();
		var hall = world.GetRoom(1);

		Assert.Throws<GameActionException>(() => Movement.Move(world, hall, Direction.South));
	}

	[Theory]
	[InlineData(Direction.North, Direction.South)]
	[InlineData(Direction.South, Direction.North)]
	[InlineData(Direction.East, Direction.West)]
	[InlineData(Direction.West, Direction.East)]
	[InlineData(Direction.Up, Direction.Down)]
	[InlineData(Direction.Down, Direction.Up)]
	public void Opposite_ReturnsTheReverseDirection(Direction direction, Direction expected)
	{
		Assert.Equal(expected, Movement.Opposite(direction));
	}
}
