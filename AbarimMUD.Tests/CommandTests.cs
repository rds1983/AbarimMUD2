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
				RoomIdRange = new RoomIdRange(1, 10),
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
			mobiles);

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
			new Player { Name = "Hero", Account = new Account { Name = "acct" }, Role = callerRole },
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
		var (context, output) = CreateContext(command: "recall");
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.MoveTo(GameContext.Game.World.GetRoom(2));

		new RecallCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Equal(65, actor.CurrentMana);
		Assert.Contains(output, l => l.Contains("The world blurs"));
	}

	[Fact]
	public void RecallCommand_NoManaStaysPut()
	{
		var (context, output) = CreateContext(command: "recall");
		var actor = (Player)context.Actor;
		actor.Class = new PlayerClass { StartingHitpoints = 200, StartingMana = 100, StartingMoves = 150 };
		actor.RestoreAll();
		actor.TrySpendMana(80);
		actor.MoveTo(GameContext.Game.World.GetRoom(2));

		new RecallCommand().Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
		Assert.Contains(output, l => l.Contains("Your power is too spent to be recalled"));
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
		var (context, output) = CreateContext(command: "north");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
		Assert.Contains(output, l => l.Contains("You go north."));
	}

	[Fact]
	public void MoveCommand_NoExitStaysPut()
	{
		var (context, output) = CreateContext(command: "south");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Contains(output, l => l.Contains("can't go south", StringComparison.OrdinalIgnoreCase));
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
	}

	[Fact]
	public void LookCommand_RendersCurrentRoom()
	{
		var (context, output) = CreateContext();
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains("Hall", output);
		Assert.Contains("A plain hall.", output);
	}

	[Fact]
	public void LookCommand_WithMatchingKeyword_ShowsMobileDescription()
	{
		var wolf = new Mobile
		{
			Id = "grayWolf",
			ShortName = "a gray wolf",
			Description = "A lean wolf with gray fur.",
			Keywords = { "wolf", "gray" },
			Level = 3,
			Hitpoints = 25,
			Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
		};

		var (context, output) = CreateContext(argument: "Gray", mobiles: wolf);
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains("a gray wolf", output);
		Assert.Contains("A lean wolf with gray fur.", output);
		Assert.Contains(output, l => l.Contains("You look at a gray wolf."));
	}

	[Fact]
	public void LookCommand_WithUnmatchedKeyword_ReportsNotFound()
	{
		var (context, output) = CreateContext(argument: "dragon");
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("do not see that here", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LookCommand_WithPlayerName_ShowsPlayerDescription()
	{
		var other = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Description = "A tall ranger with a weather-beaten cloak.",
		};

		var (context, output) = CreateContextCore(
			null, "", false, "aragorn", Array.Empty<Mobile>(), new[] { other });
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains("Aragorn", output);
		Assert.Contains("A tall ranger with a weather-beaten cloak.", output);
	}

	[Fact]
	public void LookCommand_WithPlayerWithoutDescription_ShowsFallback()
	{
		var other = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };

		var (context, output) = CreateContextCore(
			null, "", false, "Aragorn", Array.Empty<Mobile>(), new[] { other });
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("nothing special about Aragorn", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LookCommand_CanLookAtYourself()
	{
		var (context, output) = CreateContextCore(
			null, "", false, "hero", Array.Empty<Mobile>(), Array.Empty<Player>());
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("Hero"));
		Assert.DoesNotContain(output, l => l.Contains("do not see that here", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LookCommand_ShowsWornEquipmentSkippingEmptySlots()
	{
		var helm = new Item
		{
			Id = "ironHelm",
			ShortName = "an iron helm",
			Description = "An iron helm.",
			Keywords = { "helm" },
			Type = ItemType.EquipmentHead,
		};
		var other = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };

		var (context, output) = CreateContextCore(
			null, "", false, "aragorn", Array.Empty<Mobile>(), new[] { other });
		other.Equipment.Equip(new ItemInstance(helm));
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains("Equipment", output);
		Assert.Contains(output, l => l.Contains("head") && l.Contains("an iron helm"));
		// Slots the creature is not using are skipped.
		Assert.DoesNotContain(output, l => l.Contains("weapon"));
		Assert.DoesNotContain(output, l => l.Contains("(empty)"));
	}

	[Fact]
	public void NameCommand_ListsMobileKeywords()
	{
		var guard = new Mobile
		{
			Id = "cityGuard",
			ShortName = "a city guard",
			Description = "A guard.",
			Keywords = { "guard", "cityguard", "man" },
			Level = 2,
			Hitpoints = 20,
			Attacks = { new Attack { AttackType = AttackType.Hit, MaximumDamage = 3 } },
		};

		var (context, output) = CreateContext(argument: "gua", mobiles: guard);
		var command = new NameCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("guard, cityguard, man"));
		Assert.Contains(output, l => l.Contains("a city guard"));
	}

	[Fact]
	public void NameCommand_ListsPlayerNameAsKeyword()
	{
		var other = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };

		var (context, output) = CreateContextCore(
			null, "", false, "arag", Array.Empty<Mobile>(), new[] { other });
		var command = new NameCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("(Aragorn)"));
	}

	[Fact]
	public void NameCommand_WithoutArgument_AsksWhatToName()
	{
		var (context, output) = CreateContext();
		var command = new NameCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("Name what?", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void NameCommand_UnmatchedKeyword_ReportsNotFound()
	{
		var (context, output) = CreateContext(argument: "dragon");
		var command = new NameCommand();

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("do not see that here", StringComparison.OrdinalIgnoreCase));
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
	public void ForceCommand_MakesAMobileRunACommand()
	{
		var (context, output) = CreateContextCore(
			null, "force", false, "gua n", new[] { CreateGuard() }, Array.Empty<Player>(),
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		// The guard moved north into the Chamber.
		var guard = context.Game.GetRoomCreatures(context.Game.World.GetRoom(2)).Single();
		Assert.Equal("a city guard", guard.Name);
		// The caller is told what happened, but not the forced command's own output.
		Assert.Contains(output, l => l.Contains("You forced a city guard to do 'n'"));
		Assert.DoesNotContain(output, l => l.Contains("Chamber"));
	}

	[Fact]
	public void ForceCommand_CannotForceYourself()
	{
		var (context, output) = CreateContextCore(
			null, "force", false, "hero n", Array.Empty<Mobile>(), Array.Empty<Player>(),
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("You cannot force yourself", StringComparison.OrdinalIgnoreCase));
		// The caller stayed in the Hall.
		Assert.Equal(1, context.CurrentRoom.Id);
	}

	[Fact]
	public void ForceCommand_PrefixMatchingAnotherCreatureIsNotSelfForce()
	{
		// Hero's name also starts with "h"; forcing "horse" must target the horse, not fail
		// as a self-force just because "h" is a prefix of Hero's name.
		var horse = new Mobile
		{
			Id = "horse",
			ShortName = "a horse",
			Description = "A horse.",
			Keywords = { "horse" },
			Level = 1,
			Hitpoints = 10,
			Attacks = { new Attack { AttackType = AttackType.Hit, MaximumDamage = 2 } },
		};

		var (context, output) = CreateContextCore(
			null, "force", false, "h n", new[] { horse }, Array.Empty<Player>(),
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("You forced a horse to do 'n'"));
		Assert.DoesNotContain(output, l => l.Contains("force yourself", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void ForceCommand_RequiresBuilderOrHigher()
	{
		var (context, output) = CreateContextCore(
			null, "force", false, "gua n", new[] { CreateGuard() }, Array.Empty<Player>(),
			callerRole: Role.Player);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("not powerful enough"));
		// The guard did not move.
		Assert.Contains(
			context.Game.GetRoomCreatures(context.Game.World.GetRoom(1)),
			c => c.Name == "a city guard");
	}

	[Fact]
	public void ForceCommand_RefusesTargetsThatOutrankTheCaller()
	{
		var superior = new Player { Name = "Aragorn", Account = new Account { Name = "acct" }, Role = Role.Admin };

		var (context, output) = CreateContextCore(
			null, "force", false, "aragorn n", Array.Empty<Mobile>(), new[] { superior },
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("You cannot force Aragorn"));
	}

	[Fact]
	public void ForceCommand_RequiresATargetAndACommand()
	{
		var (context, output) = CreateContextCore(
			null, "force", false, "gua", Array.Empty<Mobile>(), Array.Empty<Player>(),
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("Force what?"));
	}

	[Fact]
	public void ForceCommand_UnknownSubCommandIsRejected()
	{
		var (context, output) = CreateContextCore(
			null, "force", false, "gua dance", new[] { CreateGuard() }, Array.Empty<Player>(),
			callerRole: Role.Builder);
		var command = new ForceCommand(CreateCommands());

		command.Execute(context);

		Assert.Contains(output, l => l.Contains("Unknown command 'dance'"));
	}

	[Fact]
	public void HelpCommand_ListsAllCommands()
	{
		var commands = new List<BaseCommand>
		{
			new MoveCommand(),
			new LookCommand(),
			new NameCommand(),
			new SayCommand(),
			new TellCommand(),
			new GossipCommand(),
			new ForceCommand(new List<BaseCommand>()),
			new QuitCommand(),
		};
		commands.Add(new HelpCommand(commands));

		var (context, output) = CreateContext();
		commands.OfType<HelpCommand>().Single().Execute(context);

		var text = string.Join("\n", output);
		Assert.Contains("Available commands:", text);
		Assert.Contains("north", text);
		Assert.Contains("look (l)", text);
		Assert.Contains("name <keyword>", text);
		Assert.Contains("say <message>", text);
		Assert.Contains("tell <player> <message>", text);
		Assert.Contains("gossip <message>", text);
		Assert.Contains("quit", text);
		Assert.Contains("help (h, ?)", text);
	}

	[Fact]
	public void HelpCommand_HidesStaffCommandsFromPlayers()
	{
		var commands = CreateCommands();
		var (context, output) = CreateContextCore(
			null, "", false, "", Array.Empty<Mobile>(), Array.Empty<Player>(),
			callerRole: Role.Player);
		commands.OfType<HelpCommand>().Single().Execute(context);

		var text = string.Join("\n", output);
		Assert.DoesNotContain("force", text);
	}

	[Fact]
	public void HelpCommand_ShowsStaffCommandsToBuilders()
	{
		var commands = CreateCommands();
		var (context, output) = CreateContextCore(
			null, "", false, "", Array.Empty<Mobile>(), Array.Empty<Player>(),
			callerRole: Role.Builder);
		commands.OfType<HelpCommand>().Single().Execute(context);

		var text = string.Join("\n", output);
		Assert.Contains("force <creature> <command>", text);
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
	public void KillCommand_RefusesAnotherPlayerByDefault()
	{
		var other = CreateFighter("Aragorn");

		var (context, output) = CreateContextCore(
			null, "kill", false, "aragorn", Array.Empty<Mobile>(), new[] { other });
		GiveActorHitpoints(context);

		new KillCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("cannot attack other players", StringComparison.OrdinalIgnoreCase));
		Assert.False(context.Actor.IsFighting);
		Assert.Empty(context.Game.Fights);
	}

	[Fact]
	public void KillCommand_AllowsAnotherPlayerWhenEnabled()
	{
		var other = CreateFighter("Aragorn");

		var (context, output) = CreateContextCore(
			null, "kill", false, "aragorn", Array.Empty<Mobile>(), new[] { other });
		context.Game.Settings.EnablePlayerKilling = true;
		GiveActorHitpoints(context);

		new KillCommand().Execute(context);

		Assert.DoesNotContain(output, l => l.Contains("cannot attack other players", StringComparison.OrdinalIgnoreCase));
		Assert.True(context.Actor.IsFighting);
		Assert.Contains(other, ((Player)context.Actor).ActiveFight!.DefenderSide);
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

	[Fact]
	public void ConsiderCommand_WithoutArgument_AsksWhatToConsider()
	{
		var (context, output) = CreateContext();

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("Consider what?", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void ConsiderCommand_UnknownTarget_ReportsNotFound()
	{
		var (context, output) = CreateContext(argument: "dragon");

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("do not see that here", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void ConsiderCommand_ConsidersItself()
	{
		var (context, output) = CreateContext(argument: "hero");

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("consider yourself", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void ConsiderCommand_RefusesADeadTarget()
	{
		var (context, output) = CreateContext(argument: "guard", mobiles: CreateGuard());
		var guard = context.Game.MobileInstances.Single();
		guard.TakeDamage(guard.CurrentHitpoints);

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("dead already", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void ConsiderCommand_ReportsAVerdictWithoutPercentages()
	{
		var (context, output) = CreateContext(argument: "guard", mobiles: CreateGuard());
		GiveActorHitpoints(context);

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("size up a city guard", StringComparison.OrdinalIgnoreCase));
		Assert.DoesNotContain(output, l => l.Contains('%'));
	}

	[Fact]
	public void ConsiderCommand_ReportsWhenYouCannotHarmTheTarget()
	{
		var golem = new Mobile
		{
			Id = "golem",
			ShortName = "a stone golem",
			Description = "A golem.",
			Keywords = { "golem" },
			Level = 1,
			Hitpoints = 50,
			DamageReduction = 100,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 3 } },
		};

		var (context, output) = CreateContext(argument: "golem", mobiles: golem);
		GiveActorHitpoints(context);

		new ConsiderCommand().Execute(context);

		Assert.Contains(output, l => l.Contains("cannot harm it", StringComparison.OrdinalIgnoreCase));
	}

	[Theory]
	[InlineData(1.0, 0.90, "You would win easily")]
	[InlineData(1.0, 0.50, "You would win, but it would be a hard fight")]
	[InlineData(1.0, 0.10, "You would win, but only just")]
	[InlineData(0.80, 0.90, "You would probably win")]
	[InlineData(0.50, 0.90, "It is too close to call")]
	[InlineData(0.30, 0.00, "You would likely lose")]
	[InlineData(0.20, 0.00, "You would be in grave danger")]
	[InlineData(0.05, 0.00, "You would be slaughtered")]
	public void ConsiderCommand_VerdictReflectsChanceAndCost(double winChance, double health, string expected)
	{
		var (text, _) = ConsiderCommand.Verdict(winChance, health);

		Assert.Equal(expected, text);
	}
}
