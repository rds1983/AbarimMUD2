using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public class CommandTests
{
	private static (CommandContext Context, List<string> Output) CreateContext(
		Room? room = null,
		string command = "",
		bool supportsColor = false,
		string argument = "",
		params Mobile[] mobiles)
	{
		return CreateContextCore(room, command, supportsColor, argument, mobiles, Array.Empty<Player>());
	}

	private static Account CreateAccount(string name)
	{
		var account = new Account { Name = name };
		account.SetPassword("secret");
		return account;
	}

	private static (CommandContext Context, List<string> Output) CreateContextCore(
		Room? room,
		string command,
		bool supportsColor,
		string argument,
		Mobile[] mobiles,
		Player[] players,
		Role callerRole = Role.Player)
	{
		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				IdRange = new IdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms =
				{
					new Room
					{
						Id = 1,
						Name = "Hall",
						Description = "A plain hall.",
						Exits = { [Direction.North] = new Room { Id = 2 } },
					},
					new Room { Id = 2, Name = "Chamber", Description = "A chamber." },
				},
			},
		});

		var accounts = new[] { CreateAccount("acct") };

		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			accounts,
			players,
			mobiles,
			abilities: new[] { CreateRecallAbility() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		if (mobiles.Length > 0)
		{
			foreach (var mobile in mobiles)
				world.GetRoom(1).AddMobileSpawn(mobile.Id);

			world.Areas[0].BuildSpawnSlots();
			game.RespawnAreas();
		}

		// Set the game before adding players: player stats (the unarmed attack range) read it.
		GameContext.Game = game;

		foreach (var player in players)
			game.AddPlayerInstance(player, room ?? world.GetRoom(1));

		var output = new List<string>();
		var connection = new TextConnection(new StringReader(""), new StringWriter(), supportsColor);
		var actor = game.AddPlayerInstance(
			new Player
			{
				Name = "Hero",
				Account = new Account { Name = "acct" },
				Role = callerRole,
				Class = new PlayerClass
				{
					StartingHitpoints = 100,
					StartingMana = 100,
					StartingMoves = 100,
				},
			},
			room ?? world.GetRoom(1));
		var context = new CommandContext(
			actor,
			command,
			argument,
			connection,
			output.Add);

		return (context, output);
	}

	[Fact]
	public void MoveCommand_MatchesDirectionsAndAliases()
	{
		var command = new MoveCommand();

		foreach (var name in new[] { "north", "n", "south", "s", "east", "e", "west", "w", "up", "u", "down", "d" })
			Assert.True(command.Matches(name), $"Expected {name} to match.");

		Assert.False(command.Matches("look"));
	}

	[Fact]
	public void RecallCommand_TeleportsActorToStartingRoom()
	{
		var (context, _) = CreateContext(command: "recall");
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.MoveTo(GameContext.Game.World.GetRoom(2));

		new RecallCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Equal(65, actor.CurrentMana);
	}

	[Fact]
	public void RecallCommand_NoManaStaysPut()
	{
		var (context, _) = CreateContext(command: "recall");
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.TrySpendMana(80);
		actor.MoveTo(GameContext.Game.World.GetRoom(2));

		new RecallCommand().Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
	}

	[Fact]
	public void RecallCommand_UsesTheAbilityCosts()
	{
		var (context, _) = CreateContext(command: "recall");
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.MoveTo(GameContext.Game.World.GetRoom(2));
		var ability = context.Game.Abilities["recall"];
		ability.ManaCost = 40;
		ability.MvCost = 5;

		new RecallCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Equal(60, actor.CurrentMana);
		Assert.Equal(145, actor.CurrentMoves);
	}

	[Fact]
	public void RecallCommand_EndsAFight()
	{
		var guard = CreateGuard();
		var (context, _) = CreateContext(command: "recall", mobiles: guard);
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.MoveTo(GameContext.Game.World.GetRoom(2));
		var wolf = context.Game.MobileInstances.Single();
		context.Game.StartFight(actor, wolf);

		new RecallCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Empty(context.Game.Fights);
		Assert.False(actor.IsFighting);
	}

	[Fact]
	public void MoveCommand_MovesToExitRoom()
	{
		var (context, _) = CreateContext(command: "north");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
	}

	[Fact]
	public void MoveCommand_NoExitStaysPut()
	{
		var (context, _) = CreateContext(command: "south");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
	}

	[Fact]
	public void MoveCommand_RunsForAMobileActor()
	{
		// The same command runs for a mobile as for a player: CommandContext is actor-neutral.
		var wolf = new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A wolf.",
			Keywords = { "wolf" },
			Level = 3,
			Hitpoints = 25,
			Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
		};

		var (playerContext, _) = CreateContext();
		var origin = playerContext.CurrentRoom;
		var actor = new MobileInstance(wolf, origin);
		var output = new List<string>();
		var context = new CommandContext(
			actor,
			"north",
			string.Empty,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);

		new MoveCommand().Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
		Assert.Same(actor, context.Actor);
		Assert.Equal(0, actor.CurrentMoves);
	}

	private static Mobile CreateGuard() => new()
	{
		Id = "cityGuard",
		ShortName = "a city guard",
		Description = "A guard.",
		Keywords = { "guard" },
		Level = 2,
		Hitpoints = 20,
		Attacks = { new Attack { AttackType = AttackType.Hit, MaximumDamage = 3 } },
	};

	private static Ability CreateRecallAbility() => new()
	{
		Id = "recall",
		Name = "Recall",
		Description = "Returns you to where your journey began.",
		Type = AbilityType.Spell,
		ManaCost = 35,
		Special = SpecialAbility.Recall,
		HitToUser = "You recall.",
		HitToRoom = "{user.Name} recalls.",
		ArrivalToRoom = "{user.Name} arrives.",
	};

	private static List<BaseCommand> CreateCommands()
	{
		var commands = new List<BaseCommand>
		{
			new MoveCommand(),
			new LookCommand(),
			new NameCommand(),
			new QuitCommand(),
		};
		commands.Add(new ForceCommand(commands));
		commands.Add(new HelpCommand(commands));
		return commands;
	}

	[Fact]
	public void QuitCommand_IsTerminating()
	{
		Assert.True(new QuitCommand().IsTerminating);
		Assert.Contains("quit", new QuitCommand().Names);

		// Quitting cannot be shortened, not even to "q".
		Assert.DoesNotContain("q", new QuitCommand().Names);
		Assert.False(new QuitCommand().AllowsPrefixMatch);
	}

	[Fact]
	public void KillCommand_AttacksAMobile()
	{
		var (context, _) = CreateContext(argument: "guard", mobiles: CreateGuard());
		GiveActorHitpoints(context);

		new KillCommand().Execute(context);

		Assert.True(context.Actor.IsFighting);
		Assert.Single(context.Game.Fights);
	}

	private static Player CreateFighter(string name) =>
		new()
		{
			Name = name,
			Account = new Account { Name = "acct" },
			Class = new PlayerClass { StartingHitpoints = 100, StartingMana = 10, StartingMoves = 10 },
		};

	private static void GiveActorHitpoints(CommandContext context)
	{
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 100, StartingMana = 10, StartingMoves = 10 };
		actor.RestoreAll();
	}

	[Theory]
	[InlineData(Role.Player, 6)]
	[InlineData(Role.Builder, 9)]
	[InlineData(Role.Admin, 12)]
	[InlineData(Role.Owner, 12)]
	public void HelpCommand_HidesCommandsTheCallerCannotUse(Role role, int expectedLineCount)
	{
		var commands = new List<BaseCommand>
		{
			new LookCommand(),
			new SpawnCommand(),
			new AwardCommand(),
		};
		var help = new HelpCommand(commands);
		commands.Add(help);

		var (context, output) = CreateContextCore(
			null,
			"help",
			false,
			string.Empty,
			Array.Empty<Mobile>(),
			Array.Empty<Player>(),
			role);

		help.Execute(context);

		Assert.Equal(expectedLineCount, output.Count);
	}

}
