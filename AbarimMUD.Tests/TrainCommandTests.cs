using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class TrainCommandTests
{
	private static PlayerClass CreateClass(string id) => new()
	{
		Id = id,
		Name = id,
		Description = "A class.",
		StartingHitpoints = 100,
		StartingMana = 100,
		StartingMoves = 100,
		StartingSkillPoints = 1,
	};

	private static Mobile CreateMaster() => new()
	{
		Id = "master",
		ShortName = "a master",
		Description = "A master.",
		Keywords = { "master" },
		Level = 1,
		Hitpoints = 100,
		Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static Skill CreateSkill(string id, string name, string classId, int levels = 5)
	{
		var skill = new Skill
		{
			Id = id,
			Name = name,
			Description = "A skill.",
			Class = new PlayerClass { Id = classId },
		};

		for (var i = 0; i < levels; i++)
			skill.Levels.Add(new SkillLevel());

		return skill;
	}

	private static (Game Game, Room Room, Player Player) CreateGame(
		string trainerClassId = "warrior",
		bool withTrainer = true,
		string playerClassId = "warrior",
		SkillCost[]? skillCosts = null,
		params Skill[] skills)
	{
		var room = new Room { Id = 1, Name = "Guild Hall", Description = "A guild hall." };
		if (withTrainer)
			room.AddAreaMobileSpawn(1);

		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
		};

		if (withTrainer)
		{
			area.Mobiles.Add(new AreaMobile
			{
				Id = 1,
				Mobile = new Mobile { Id = "master" },
				Class = new PlayerClass { Id = trainerClassId },
				ShortNameOverride = $"the {trainerClassId} guildmaster",
				KeywordsOverride = new List<string> { "guildmaster" },
			});
		}

		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateMaster() },
			playerClasses: new[] { CreateClass("warrior"), CreateClass("rogue"), CreateClass("monk") },
			skills: skills,
			skillCosts: skillCosts ?? Enumerable.Range(0, 101)
				.Select(points => new SkillCost
				{
					PointsSpent = points,
					Gold = (points + 1) * 10L,
				})
				.ToArray(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();

		var player = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass { Id = playerClassId },
			SkillPoints = 1,
			Gold = 100,
		};
		game.AddPlayerInstance(player, room);
		return (game, room, player);
	}

	private static (List<string> Output, StringWriter PlayerOutput) Execute(
		Player player,
		string argument,
		bool attachSession = false)
	{
		var playerOutput = new StringWriter();
		if (attachSession)
		{
			player.Session = new GameSession(
				new TextConnection(new StringReader(""), playerOutput));
		}

		var output = new List<string>();
		var context = new CommandContext(
			player,
			"train",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		new TrainCommand().Execute(context);
		return (output, playerOutput);
	}

	[Fact]
	public void Train_WithoutGuildMaster_DoesNothing()
	{
		var skill = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(withTrainer: false, skills: skill);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));

		var (output, _) = Execute(player, "melee");

		Assert.NotEmpty(output);
		Assert.Equal(1, player.Skills[0].Level);
		Assert.Equal(1, player.SkillPoints);
	}

	[Fact]
	public void Train_ListsTrainableSkillsThroughGuildMaster()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var strength = CreateSkill("strength", "Strength", "warrior");
		var backstab = CreateSkill("backstab", "Backstab", "rogue");
		var (_, _, player) = CreateGame(skills: new[] { melee, strength, backstab });

		var (_, playerOutput) = Execute(player, string.Empty, attachSession: true);

		Assert.NotEmpty(playerOutput.ToString());
		Assert.Empty(player.Skills);
		Assert.Equal(1, player.SkillPoints);
	}

	[Fact]
	public void Train_AdvancesSkillAndSpendsPoint()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 5;

		var (output, _) = Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
		Assert.Equal(1, player.SkillPointsSpent);
		Assert.Equal(90L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_MatchesSkillByNamePrefix()
	{
		var martialArts = CreateSkill("martialArts", "Martial Arts", "monk");
		var (game, _, player) = CreateGame(
			trainerClassId: "monk",
			playerClassId: "monk",
			skills: martialArts);
		player.Skills.Add(new PlayerSkill(game.Skills["martialArts"], 1));
		player.Level = 5;

		Execute(player, "martial");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
		Assert.Equal(1, player.SkillPointsSpent);
		Assert.Equal(90L, player.Gold);
	}

	[Fact]
	public void Train_HalvesLevelRequirementForPrimaryClassSkill()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 4;

		Execute(player, "melee");

		Assert.Equal(1, player.Skills[0].Level);
		Assert.Equal(1, player.SkillPoints);

		player.Level = 5;
		Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
	}

	[Fact]
	public void Train_RequiresFullLevelForOtherClassSkill()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(playerClassId: "rogue", skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 9;

		Execute(player, "melee");

		Assert.Equal(1, player.Skills[0].Level);
		Assert.Equal(1, player.SkillPoints);

		player.Level = 10;
		Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
	}

	[Fact]
	public void Train_RequiresLevel40ForFinalSkillLevelOfOtherClass()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(playerClassId: "rogue", skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 4));
		player.Level = 39;

		Execute(player, "melee");

		Assert.Equal(4, player.Skills[0].Level);
		Assert.Equal(1, player.SkillPoints);

		player.Level = 40;
		Execute(player, "melee");

		Assert.Equal(5, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
	}

	[Fact]
	public void Train_DoesNotExceedMaxLevel()
	{
		var melee = CreateSkill("melee", "Melee", "warrior", levels: 2);
		var (game, _, player) = CreateGame(skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 2));
		player.SkillPoints = 3;

		var (output, _) = Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(3, player.SkillPoints);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_RequiresSkillPoint()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 5;
		player.SkillPoints = 0;

		var (output, _) = Execute(player, "melee");

		Assert.Equal(1, player.Skills[0].Level);
		Assert.Equal(0, player.SkillPoints);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_RejectsSkillOfAnotherClass()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var backstab = CreateSkill("backstab", "Backstab", "rogue");
		var (game, _, player) = CreateGame(skills: new[] { melee, backstab });
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Skills.Add(new PlayerSkill(game.Skills["backstab"], 1));

		var (output, _) = Execute(player, "backstab");

		Assert.Equal(1, player.Skills[1].Level);
		Assert.Equal(1, player.SkillPoints);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_LearnsUnknownTrainerSkill()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var strength = CreateSkill("strength", "Strength", "warrior");
		var (game, _, player) = CreateGame(skills: new[] { melee, strength });
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));

		var (output, _) = Execute(player, "strength");

		Assert.Equal(2, player.Skills.Count);
		var learned = Assert.Single(player.Skills, skill => skill.Skill.Id == "strength");
		Assert.Equal(1, learned.Level);
		Assert.Equal(0, player.SkillPoints);
		Assert.Equal(1, player.SkillPointsSpent);
		Assert.Equal(90L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_RequiresGoldToTrain()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 5;
		player.Gold = 9;

		var (output, _) = Execute(player, "melee");

		Assert.Equal(1, player.Skills[0].Level);
		Assert.Equal(1, player.SkillPoints);
		Assert.Equal(0, player.SkillPointsSpent);
		Assert.Equal(9L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void Train_GoldCostIncreasesWithSpentSkillPoints()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(
			skillCosts: new[]
			{
				new SkillCost { PointsSpent = 0, Gold = 10 },
				new SkillCost { PointsSpent = 1, Gold = 50 },
				new SkillCost { PointsSpent = 2, Gold = 100 },
			},
			skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 10;
		player.SkillPoints = 2;

		Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(90L, player.Gold);
		Assert.Equal(1, player.SkillPointsSpent);

		Execute(player, "melee");

		Assert.Equal(3, player.Skills[0].Level);
		Assert.Equal(40L, player.Gold);
		Assert.Equal(2, player.SkillPointsSpent);
	}

	[Fact]
	public void Train_UsesHighestCostBeyondHundredSpentPoints()
	{
		var melee = CreateSkill("melee", "Melee", "warrior");
		var (game, _, player) = CreateGame(
			skillCosts: new[]
			{
				new SkillCost { PointsSpent = 0, Gold = 10 },
				new SkillCost { PointsSpent = 100, Gold = 500 },
			},
			skills: melee);
		player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
		player.Level = 5;
		player.SkillPointsSpent = 150;
		player.Gold = 500;

		Execute(player, "melee");

		Assert.Equal(2, player.Skills[0].Level);
		Assert.Equal(151, player.SkillPointsSpent);
		Assert.Equal(0L, player.Gold);
	}

	[Fact]
	public void Train_SavesPlayer()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-train-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);

		try
		{
			GameContext.Store = new GameStore(dataDirectory);
			var melee = CreateSkill("melee", "Melee", "warrior");
			var (game, _, player) = CreateGame(skills: melee);
			player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));
			player.Level = 5;

			Execute(player, "melee");

			var path = AccountPaths.GetPlayerFilePath(
				dataDirectory, player.Account.Name, player.Name);
			Assert.True(File.Exists(path));
			var saved = GameDataSerializer.DeserializePlayer(File.ReadAllText(path));
			Assert.Equal(0, saved.SkillPoints);
			Assert.Equal(1, saved.SkillPointsSpent);
			Assert.Equal(90L, saved.Gold);
			Assert.Equal(2, Assert.Single(saved.Skills).Level);
		}
		finally
		{
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}
}
