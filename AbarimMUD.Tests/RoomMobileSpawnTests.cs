using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class RoomMobileSpawnTests
{
	private static Room CreateRoom() => new()
	{
		Id = 1,
		Name = "Hall",
		Description = "A hall.",
	};

	[Fact]
	public void Validate_AcceptsEmptySpawns()
	{
		var room = CreateRoom();

		room.Validate();

		Assert.Empty(room.MobileSpawns);
	}

	[Fact]
	public void Validate_AcceptsSpawnIds()
	{
		var room = CreateRoom();
		room.MobileSpawns.Add("grayWolf");

		room.Validate();
	}

	[Fact]
	public void Validate_RejectsBlankSpawnId()
	{
		var room = CreateRoom();
		room.MobileSpawns.Add("  ");

		Assert.Throws<GameDataException>(room.Validate);
	}

	[Fact]
	public void Validate_RejectsNullSpawns()
	{
		var room = CreateRoom();
		room.MobileSpawns = null!;

		Assert.Throws<GameDataException>(room.Validate);
	}

	private static World CreateWorld(params Room[] rooms) => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			RoomIdRange = new RoomIdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms = rooms.ToList(),
		},
	});

	private static Mobile CreateMobile() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 3,
		Hitpoints = 25,
		Attacks = { new MobileAttack { AttackType = AttackType.Bite, MinimumDamage = 2, MaximumDamage = 5 } },
	};

	[Fact]
	public void Game_AcceptsSpawnOfKnownMobile()
	{
		var room = CreateRoom();
		room.MobileSpawns.Add("grayWolf");

		var game = new Game(
			CreateWorld(room),
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() });

		Assert.Single(game.Mobiles);
	}

	[Fact]
	public void Game_RejectsSpawnOfUnknownMobile()
	{
		var room = CreateRoom();
		room.MobileSpawns.Add("dragon");

		Assert.Throws<GameDataException>(() => new Game(
			CreateWorld(room),
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMobile() }));
	}
}
