using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class MobileInstanceTests
{
	private static Room CreateRoom() => new() { Id = 1, Name = "Room", Description = "A room." };

	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 1,
		Hitpoints = 50,
		ArmorClass = 1,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 2 } },
	};

	[Fact]
	public void ChangingTheDefinitionStatsInvalidatesCachedStats()
	{
		var wolf = CreateWolf();
		var instance = new MobileInstance(wolf, CreateRoom());

		Assert.Equal(50, instance.MaxHitpoints);

		wolf.Hitpoints = 80;

		Assert.Equal(80, instance.MaxHitpoints);
	}

	[Fact]
	public void AreaMobileForwardsBaseStatChanges()
	{
		var wolf = CreateWolf();
		var areaMobile = new AreaMobile { Id = 1, Mobile = wolf };
		var instance = new MobileInstance(areaMobile, CreateRoom());

		Assert.Equal(50, instance.MaxHitpoints);

		wolf.Hitpoints = 80;

		Assert.Equal(80, instance.MaxHitpoints);
	}

	[Fact]
	public void RemovingTheMobileStopsListeningToTheDefinition()
	{
		var room = CreateRoom();
		room.AddMobileSpawn("grayWolf");

		var wolf = CreateWolf();
		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
		};

		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { wolf },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.RespawnAreas();
		var instance = Assert.Single(game.MobileInstances);
		Assert.Equal(50, instance.MaxHitpoints);

		Assert.True(game.RemoveMobile(instance));
		wolf.Hitpoints = 80;

		// Detached on removal, so the cached value is not refreshed.
		Assert.Equal(50, instance.MaxHitpoints);
	}
}
