using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class SpawnCommandTests
{
	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 1,
		Hitpoints = 10,
		Attacks = { new Attack { AttackType = AttackType.Bite, MinimumDamage = 1, MaximumDamage = 1 } },
	};

	private static (Game Game, Room Room, Player Player) CreateGame(Role role = Role.Builder)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		var area = new Area
		{
			Name = "Area",
			Description = "Desc",
			IdRange = new IdRange(1, 50),
			RepopPeriodMinutes = 5,
			Rooms = { room },
			Mobiles =
			{
				new AreaMobile
				{
					Id = 4,
					Mobile = new Mobile { Id = "grayWolf" },
					ShortNameOverride = "the old gray wolf",
					KeywordsOverride = new List<string> { "wolf", "old" },
				},
			},
		};

		var game = new Game(
			new World(new[] { area }),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		var player = new Player
		{
			Name = "Builder",
			Account = new Account { Name = "acct" },
			Role = role,
			Class = new PlayerClass { Id = "warrior" },
		};
		game.AddPlayerInstance(player, room);
		return (game, room, player);
	}

	private static List<string> Execute(Player actor, string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			actor,
			"spawn",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		new SpawnCommand().Execute(context);
		return output;
	}

	[Fact]
	public void SpawnCommand_IsAvailableFromBuilder()
	{
		var command = new SpawnCommand();

		Assert.Equal(Role.Builder, command.MinRole);
		Assert.False(command.IsAvailableTo(Role.Player));
		Assert.True(command.IsAvailableTo(Role.Builder));
		Assert.True(command.IsAvailableTo(Role.Admin));
		Assert.True(command.IsAvailableTo(Role.Owner));
	}

	[Fact]
	public void SpawnCommand_SpawnsGlobalMobileInPlayerRoom()
	{
		var (game, room, player) = CreateGame();

		var output = Execute(player, "mobile grayWolf");

		var instance = Assert.Single(game.MobileInstances);
		Assert.Same(game.Mobiles["grayWolf"], instance.Definition);
		Assert.Same(room, instance.CurrentRoom);
		Assert.Contains(instance, game.GetRoomCreatures(room));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void SpawnCommand_SpawnsAreaMobileByNumericId()
	{
		var (game, room, player) = CreateGame();

		Execute(player, "mobile 4");

		var instance = Assert.Single(game.MobileInstances);
		var areaMobile = Assert.IsType<AreaMobile>(instance.Definition);
		Assert.Equal(4, areaMobile.Id);
		Assert.Same(room, instance.CurrentRoom);
	}

	[Fact]
	public void SpawnCommand_IsRefusedForPlayerRole()
	{
		var (game, _, player) = CreateGame(Role.Player);

		var output = Execute(player, "mobile grayWolf");

		Assert.Empty(game.MobileInstances);
		Assert.NotEmpty(output);
	}

	[Theory]
	[InlineData("")]
	[InlineData("mobile")]
	[InlineData("wolf grayWolf")]
	[InlineData("mobile grayWolf extra")]
	[InlineData("mobile missing")]
	[InlineData("mobile 99")]
	public void SpawnCommand_RejectsInvalidArguments(string argument)
	{
		var (game, _, player) = CreateGame();

		var output = Execute(player, argument);

		Assert.Empty(game.MobileInstances);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void ForceCommand_RefusesCommandsTheTargetCannotUse()
	{
		var (game, room, actor) = CreateGame(Role.Builder);
		var target = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Role = Role.Player,
			Class = new PlayerClass { Id = "warrior" },
		};
		game.AddPlayerInstance(target, room);
		var targetOutput = new StringWriter();
		target.Session = new GameSession(
			new TextConnection(new StringReader(""), targetOutput));

		var commands = new List<BaseCommand> { new SpawnCommand(), new LookCommand() };
		var output = new List<string>();
		var context = new CommandContext(
			actor,
			"force",
			"Hero spawn mobile grayWolf",
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);

		new ForceCommand(commands).Execute(context);

		Assert.Empty(game.MobileInstances);
		Assert.Empty(targetOutput.ToString());
		Assert.NotEmpty(output);
	}
}
