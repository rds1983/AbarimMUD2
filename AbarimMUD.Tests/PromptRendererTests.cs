using AbarimMUD.Console;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class PromptRendererTests
{
	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 1,
		Hitpoints = 200,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 2 } },
	};

	private static Player CreatePlayer() => new()
	{
		Name = "Aragorn",
		Account = new Account { Name = "acct" },
		Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 100,
			StartingMana = 0,
			StartingMoves = 0,
		},
	};

	private static Game CreateWorld(out Player player, out MobileInstance wolf)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		room.AddMobileSpawn("grayWolf");

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		GameContext.Game = game;

		player = CreatePlayer();
		game.AddPlayerInstance(player, room);
		wolf = Assert.Single(game.MobileInstances);
		return game;
	}

	[Fact]
	public void TargetHealthPercent_IsNullWhenNotFighting()
	{
		CreateWorld(out var player, out _);

		Assert.Null(PromptRenderer.TargetHealthPercent(player));
	}

	[Fact]
	public void TargetHealthPercent_StartsAtFull()
	{
		var game = CreateWorld(out var player, out var wolf);
		game.StartFight(player, wolf);

		Assert.Equal(100, PromptRenderer.TargetHealthPercent(player));
	}

	[Fact]
	public void TargetHealthPercent_ReflectsDamageTaken()
	{
		var game = CreateWorld(out var player, out var wolf);
		game.StartFight(player, wolf);

		wolf.TakeDamage(wolf.CurrentHitpoints / 4);

		Assert.Equal(75, PromptRenderer.TargetHealthPercent(player));
	}

	[Fact]
	public void TargetHealthPercent_IsNullOnceTheOpponentDies()
	{
		var game = CreateWorld(out var player, out var wolf);
		game.StartFight(player, wolf);

		wolf.TakeDamage(wolf.CurrentHitpoints);

		Assert.Null(PromptRenderer.TargetHealthPercent(player));
	}
}
