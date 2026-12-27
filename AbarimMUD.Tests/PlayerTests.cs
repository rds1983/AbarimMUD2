using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class PlayerTests
{
	private static Room CreateRoom(int id, string name) =>
		new() { Id = id, Name = name, Description = "A room." };

	private static World CreateWorld(params Room[] rooms) => new(new[]
	{
		new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 10),
			RepopPeriodMinutes = 5,
			Rooms = rooms.ToList(),
		},
	});

	private static Game CreateGame(params Room[] rooms) => new(
		CreateWorld(rooms),
		new GameSettings { StartingRoom = new Room { Id = rooms[0].Id  }},
		Array.Empty<Account>(),
		Array.Empty<Player>(),
		moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

	private static Player CreatePlayer(string name) =>
		new() { Name = name, Account = new Account { Name = "account" } };

	public PlayerTests()
	{
		// A player's stats (the unarmed attack range) read the game settings.
		GameContext.Game = CreateGame(CreateRoom(1, "Meadow"));
	}

	[Fact]
	public void Player_IsACreature()
	{
		Assert.IsAssignableFrom<Creature>(CreatePlayer("Aragorn"));
	}

	[Fact]
	public void Player_StartsOffline()
	{
		var player = CreatePlayer("Aragorn");

		Assert.Null(player.CurrentRoom);
		Assert.False(player.IsInWorld);
	}

	[Fact]
	public void AddPlayerInstance_TracksPlayerInRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");

		game.AddPlayerInstance(player, meadow);

		Assert.Same(player, Assert.Single(game.GetRoomPlayers(meadow)));
		Assert.Single(game.PlayerInstances);
	}

	[Fact]
	public void AddPlayerInstance_IsIdempotentAndMoves()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		var game = CreateGame(meadow, forest);
		var player = CreatePlayer("Aragorn");

		game.AddPlayerInstance(player, meadow);
		game.AddPlayerInstance(player, forest);

		Assert.Single(game.PlayerInstances);
		Assert.Empty(game.GetRoomPlayers(meadow));
		Assert.Same(player, Assert.Single(game.GetRoomPlayers(forest)));
	}

	[Fact]
	public void RemovePlayerInstance_TakesPlayerOutOfTheWorld()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");
		game.AddPlayerInstance(player, meadow);

		Assert.True(game.RemovePlayerInstance(player));

		Assert.Empty(game.PlayerInstances);
		Assert.Empty(game.GetRoomPlayers(meadow));
		Assert.Null(player.CurrentRoom);
	}

	[Fact]
	public void RemovePlayerInstance_ReturnsFalseWhenNotPresent()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);

		Assert.False(game.RemovePlayerInstance(CreatePlayer("Ghost")));
	}

	[Fact]
	public void GetRoomPlayers_OnlyReturnsPlayersInThatRoom()
	{
		var meadow = CreateRoom(1, "Meadow");
		var forest = CreateRoom(2, "Forest");
		var game = CreateGame(meadow, forest);

		game.AddPlayerInstance(CreatePlayer("Aragorn"), meadow);
		game.AddPlayerInstance(CreatePlayer("Legolas"), forest);

		Assert.Equal("Aragorn", Assert.Single(game.GetRoomPlayers(meadow)).Name);
		Assert.Equal("Legolas", Assert.Single(game.GetRoomPlayers(forest)).Name);
	}

	[Fact]
	public void AddPlayerInstance_FillsCurrentStatsToMax()
	{
		var meadow = CreateRoom(1, "Meadow");
		var game = CreateGame(meadow);
		var player = CreatePlayer("Aragorn");
		player.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };

		var instance = game.AddPlayerInstance(player, meadow);

		Assert.Equal(instance.MaxHitpoints, instance.CurrentHitpoints);
		Assert.Equal(instance.MaxMana, instance.CurrentMana);
		Assert.Equal(instance.MaxMoves, instance.CurrentMoves);
	}

	[Fact]
	public void TrySpendMana_SpendsWhenEnoughElseNothing()
	{
		var player = CreatePlayer("Aragorn");
		player.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		player.RestoreAll();

		Assert.True(player.TrySpendMana(35));
		Assert.Equal(65, player.CurrentMana);

		Assert.False(player.TrySpendMana(100));
		Assert.Equal(65, player.CurrentMana);
	}

	[Fact]
	public void Player_RejectsNegativeExperience()
	{
		var player = CreatePlayer("Aragorn");
		player.Experience = -1;

		Assert.Throws<GameDataException>(player.Validate);
	}

	[Fact]
	public void Player_RejectsNegativeSkillPoints()
	{
		var player = CreatePlayer("Aragorn");
		player.SkillPoints = -1;

		Assert.Throws<GameDataException>(player.Validate);
	}

	[Fact]
	public void GainGold_AddsGold()
	{
		var player = CreatePlayer("Aragorn");

		player.GainGold(50);

		Assert.Equal(50L, player.Gold);
	}

	[Fact]
	public void Player_RejectsNegativeGold()
	{
		var player = CreatePlayer("Aragorn");
		player.Gold = -1;

		Assert.Throws<GameDataException>(player.Validate);
	}

	private static Game CreateLevelingGame(params LevelCost[] levelCosts) => new(
		CreateWorld(CreateRoom(1, "Meadow")),
		new GameSettings { StartingRoom = new Room { Id = 1 } },
		Array.Empty<Account>(),
		Array.Empty<Player>(),
		levelCosts: levelCosts.Length > 0
			? levelCosts
			: new[]
			{
				new LevelCost { Level = 2, Experience = 2000 },
				new LevelCost { Level = 3, Experience = 4000 },
			},
		moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

	private static Player CreateLevelingPlayer(Game game)
	{
		var player = CreatePlayer("Aragorn");
		player.Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 200,
			StartingMana = 100,
			StartingMoves = 150,
			HitpointsPerLevel = 12,
			ManaPerLevel = 5,
			MovesPerLevel = 8,
		};
		game.AddPlayerInstance(player, game.World.GetRoom(1));
		return player;
	}

	[Fact]
	public void GainExperience_LevelsUpAndGrantsAttributeGains()
	{
		var game = CreateLevelingGame();
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);
		player.TakeDamage(50);

		var gains = player.GainExperience(2000);

		Assert.Equal(2, player.Level);
		Assert.Equal(0, player.Experience);
		Assert.Equal(1, player.SkillPoints);
		Assert.Equal(new LevelUpGain(2, 12, 5, 8, 1), Assert.Single(gains));
		Assert.Equal(212, player.MaxHitpoints);
		Assert.Equal(150, player.CurrentHitpoints);
		Assert.Equal(105, player.MaxMana);
		Assert.Equal(100, player.CurrentMana);
		Assert.Equal(158, player.MaxMoves);
		Assert.Equal(150, player.CurrentMoves);
	}

	[Fact]
	public void GainExperience_BelowThresholdDoesNotLevelUp()
	{
		var game = CreateLevelingGame();
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);

		var gains = player.GainExperience(500);

		Assert.Empty(gains);
		Assert.Equal(1, player.Level);
		Assert.Equal(500, player.Experience);
		Assert.Equal(0, player.SkillPoints);
		Assert.Equal(200, player.MaxHitpoints);
		Assert.Equal(200, player.CurrentHitpoints);
	}

	[Fact]
	public void GainExperience_CanCrossMultipleLevels()
	{
		var game = CreateLevelingGame();
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);

		var gains = player.GainExperience(6700);

		Assert.Equal(3, player.Level);
		Assert.Equal(700, player.Experience);
		Assert.Equal(2, player.SkillPoints);
		Assert.Collection(
			gains,
			gain => Assert.Equal(new LevelUpGain(2, 12, 5, 8, 1), gain),
			gain => Assert.Equal(new LevelUpGain(3, 12, 5, 8, 1), gain));
		Assert.Equal(224, player.MaxHitpoints);
		Assert.Equal(200, player.CurrentHitpoints);
		Assert.Equal(110, player.MaxMana);
		Assert.Equal(100, player.CurrentMana);
		Assert.Equal(166, player.MaxMoves);
		Assert.Equal(150, player.CurrentMoves);
	}

	[Fact]
	public void GainExperience_AwardsBonusSkillPointAtTenthLevel()
	{
		var game = CreateLevelingGame(new LevelCost { Level = 10, Experience = 500 });
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);
		player.Level = 9;

		var gains = player.GainExperience(500);

		Assert.Equal(10, player.Level);
		Assert.Equal(0, player.Experience);
		Assert.Equal(2, player.SkillPoints);
		Assert.Equal(new LevelUpGain(10, 12, 5, 8, 2), Assert.Single(gains));
	}

	[Fact]
	public void GainExperience_CarriesRemainderAfterSubtractingLevelCost()
	{
		var game = CreateLevelingGame();
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);

		var gains = player.GainExperience(2700);

		Assert.Equal(2, player.Level);
		Assert.Equal(700, player.Experience);
		Assert.Single(gains);
	}

	[Fact]
	public void GainExperience_RejectsNegativeAmount()
	{
		var game = CreateLevelingGame();
		GameContext.Game = game;
		var player = CreateLevelingPlayer(game);

		Assert.Throws<ArgumentOutOfRangeException>(() => player.GainExperience(-1));
	}
}
