using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class AwardCommandTests
{
	private static Account CreateAccount(string name)
	{
		var account = new Account { Name = name };
		account.SetPassword("secret");
		return account;
	}

	private static PlayerClass CreateClass() => new()
	{
		Id = "warrior",
		Name = "Warrior",
		Description = "A disciplined fighter.",
		StartingHitpoints = 200,
		StartingMana = 100,
		StartingMoves = 150,
		HitpointsPerLevel = 12,
		ManaPerLevel = 5,
		MovesPerLevel = 8,
	};

	private static (Game Game, Player Actor, Player Target) CreateGame(
		Role callerRole,
		bool targetOnline = true)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		var adminAccount = CreateAccount("admin");
		var targetAccount = CreateAccount("rds");

		var actor = new Player
		{
			Name = "Admin",
			Account = adminAccount,
			Role = callerRole,
			Class = new PlayerClass { Id = "warrior" },
		};
		var target = new Player
		{
			Name = "Rds",
			Account = targetAccount,
			Role = Role.Player,
			Class = new PlayerClass { Id = "warrior" },
		};

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			new[] { adminAccount, targetAccount },
			new[] { actor, target },
			playerClasses: new[] { CreateClass() },
			levelCosts: new[]
			{
				new LevelCost { Level = 2, Experience = 2000 },
				new LevelCost { Level = 3, Experience = 4000 },
			},
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.AddPlayerInstance(actor, room);
		if (targetOnline)
			game.AddPlayerInstance(target, room);

		return (game, actor, target);
	}

	private static List<string> Execute(Player actor, string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			actor,
			"award",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		new AwardCommand().Execute(context);
		return output;
	}

	[Fact]
	public void AwardCommand_IsAvailableOnlyFromAdmin()
	{
		var command = new AwardCommand();

		Assert.Equal(Role.Admin, command.MinRole);
		Assert.False(command.IsAvailableTo(Role.Player));
		Assert.False(command.IsAvailableTo(Role.Builder));
		Assert.True(command.IsAvailableTo(Role.Admin));
		Assert.True(command.IsAvailableTo(Role.Owner));
		Assert.Equal("award xp|sp|gold <amount> <player>", command.Usage);
	}

	[Fact]
	public void AwardCommand_AdminAwardsXpAndLevelsUpTarget()
	{
		var (_, actor, target) = CreateGame(Role.Admin);
		var targetOutput = new StringWriter();
		target.Session = new GameSession(
			new TextConnection(new StringReader(""), targetOutput));

		var output = Execute(actor, "xp 10000 rds");

		Assert.Equal(10000L, target.Experience);
		Assert.Equal(3, target.Level);
		Assert.Equal(2, target.SkillPoints);
		Assert.Equal(224, target.MaxHitpoints);
		Assert.Equal(200, target.CurrentHitpoints);
		Assert.NotEmpty(output);
		Assert.NotEmpty(targetOutput.ToString());
	}

	[Fact]
	public void AwardCommand_AdminAwardsSkillPoints()
	{
		var (_, actor, target) = CreateGame(Role.Admin);
		var targetOutput = new StringWriter();
		target.Session = new GameSession(
			new TextConnection(new StringReader(""), targetOutput));

		var output = Execute(actor, "sp 2 rds");

		Assert.Equal(2, target.SkillPoints);
		Assert.Equal(0L, target.Experience);
		Assert.Equal(1, target.Level);
		Assert.NotEmpty(output);
		Assert.NotEmpty(targetOutput.ToString());
	}

	[Fact]
	public void AwardCommand_AdminAwardsGold()
	{
		var (_, actor, target) = CreateGame(Role.Admin);
		var targetOutput = new StringWriter();
		target.Session = new GameSession(
			new TextConnection(new StringReader(""), targetOutput));

		var output = Execute(actor, "gold 50 rds");

		Assert.Equal(50L, target.Gold);
		Assert.Equal(0L, target.Experience);
		Assert.Equal(0, target.SkillPoints);
		Assert.NotEmpty(output);
		Assert.NotEmpty(targetOutput.ToString());
	}

	[Fact]
	public void AwardCommand_SavesTargetPlayer()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-award-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);

		try
		{
			GameContext.Store = new GameStore(dataDirectory);
			var (_, actor, target) = CreateGame(Role.Admin);

			Execute(actor, "xp 10000 rds");
			Execute(actor, "sp 2 rds");
			Execute(actor, "gold 50 rds");

			var path = AccountPaths.GetPlayerFilePath(
				dataDirectory, target.Account.Name, target.Name);
			Assert.True(File.Exists(path));
			var saved = GameDataSerializer.DeserializePlayer(File.ReadAllText(path));
			Assert.Equal(10000L, saved.Experience);
			Assert.Equal(3, saved.Level);
			Assert.Equal(4, saved.SkillPoints);
			Assert.Equal(50L, saved.Gold);
			Assert.Contains("\"gold\": \"50\"", File.ReadAllText(path));
		}
		finally
		{
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}

	[Fact]
	public void AwardCommand_LowerRoleIsRefused()
	{
		var (_, actor, target) = CreateGame(Role.Builder);

		var output = Execute(actor, "xp 10000 rds");

		Assert.Equal(0L, target.Experience);
		Assert.Equal(1, target.Level);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void AwardCommand_AwardsOfflinePlayer()
	{
		var (_, actor, target) = CreateGame(Role.Admin, targetOnline: false);

		var output = Execute(actor, "xp 10000 rds");

		Assert.Equal(10000L, target.Experience);
		Assert.Equal(3, target.Level);
		Assert.Equal(224, target.MaxHitpoints);
		Assert.NotEmpty(output);
	}

	[Theory]
	[InlineData("")]
	[InlineData("xp")]
	[InlineData("xp 100")]
	[InlineData("xp zero rds")]
	[InlineData("xp 0 rds")]
	[InlineData("xp -5 rds")]
	[InlineData("silver 100 rds")]
	[InlineData("sp zero rds")]
	[InlineData("sp 0 rds")]
	[InlineData("sp -2 rds")]
	[InlineData("sp 2 nobody")]
	[InlineData("gold 0 rds")]
	[InlineData("gold -5 rds")]
	[InlineData("gold 5 nobody")]
	[InlineData("xp 100 nobody")]
	[InlineData("xp 100 rds extra")]
	public void AwardCommand_RejectsInvalidArguments(string argument)
	{
		var (_, actor, target) = CreateGame(Role.Admin);

		var output = Execute(actor, argument);

		Assert.Equal(0L, target.Experience);
		Assert.Equal(0, target.SkillPoints);
		Assert.Equal(0L, target.Gold);
		Assert.Equal(1, target.Level);
		Assert.NotEmpty(output);
	}
}
