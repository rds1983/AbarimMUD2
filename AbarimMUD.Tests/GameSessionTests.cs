using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class GameSessionTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-session-tests-" + Guid.NewGuid().ToString("N"));

	private readonly Game _game;
	private readonly GameStore _store;

	private readonly Item _helm = new()
	{
		Id = "ironHelm",
		ShortName = "an iron helm",
		Description = "An iron helm.",
		Keywords = { "helm" },
		Type = ItemType.EquipmentHead,
		WornAffects = { [ModifierType.ArmorClass] = 5 },
	};

	private readonly Item _potion = new()
	{
		Id = "healingPotion",
		ShortName = "a healing potion",
		Description = "A healing potion.",
		Keywords = { "potion" },
		Type = ItemType.Potion,
	};

	private Inventory CreateStartingInventory()
	{
		var inventory = new Inventory();
		inventory.Add(new ItemInstance(_potion), 2);
		inventory.Add(new ItemInstance(_spareHelm), 1);
		return inventory;
	}

	private readonly Item _spareHelm = new()
	{
		Id = "leatherCap",
		ShortName = "a leather cap",
		Description = "A leather cap.",
		Keywords = { "cap" },
		Type = ItemType.EquipmentHead,
	};

	public GameSessionTests()
	{
		Directory.CreateDirectory(_dataDirectory);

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
						Name = "Meadow",
						Description = "A grassy meadow.",
						Exits = { [Direction.East] = new Room { Id = 2 } },
					},
					new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
				},
			},
		});

		_game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			playerClasses: new[]
			{
				new PlayerClass
				{
					Id = "warrior",
					Name = "Warrior",
					Description = "A fighter.",
					StartingHitpoints = 200,
					StartingMana = 100,
					StartingMoves = 150,
					HitpointsPerLevel = 12,
					ManaPerLevel = 0,
					MovesPerLevel = 8,
					StartingEquipment = { _helm },
					StartingInventory = CreateStartingInventory(),
				},
			},
			items: new[] { _helm, _potion, _spareHelm });
		_store = new GameStore(_dataDirectory);
		GameContext.Game = _game;
		GameContext.Store = _store;
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private string Run(string input, bool supportsColor = false) =>
		SessionRunner.Run(_game, _store, _dataDirectory, input, supportsColor);

	[Fact]
	public void RegisterThenLoginAndQuit()
	{
		var output = Run("2\nhero\nsecret\nsecret\nq\n1\nhero\nsecret\nq\nq\n");

		Assert.Contains("Account 'hero' created.", output);
		Assert.Contains("Welcome back, hero.", output);
		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public void RegisterWithMismatchedConfirmationIsCancelled()
	{
		var output = Run("2\nhero\nsecret\nwrong\n");

		Assert.Contains("Passwords do not match. Registration cancelled.", output);
		Assert.DoesNotContain("Account 'hero' created.", output);
		Assert.False(_game.TryGetAccount("hero", out _));
	}

	[Fact]
	public void CreatePlayerThenPlayAndMove()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Create this player?", output);
		Assert.Contains("Name: Aragorn", output);
		Assert.Contains("Sex: male", output);
		Assert.Contains("Class: Warrior", output);
		Assert.Contains("This is the first player in the game; it will be given the Owner role.", output);
		Assert.Contains("Player 'Aragorn' created: Warrior, male, role Owner.", output);
		Assert.Contains("'Aragorn' is the first player, so it is now the Owner of the game.", output);
		Assert.Contains("Meadow", output);
		Assert.Contains("Forest", output);
	}

	[Fact]
	public void CommandAliases_ResolveByPrefix()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"sco\n" +       // score
			"equip\n" +     // equipment
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("Hit points:", text);   // from score
		Assert.Contains("Equipment", text);      // from equipment
		Assert.DoesNotContain("Unknown command", text);
	}

	[Fact]
	public void AmbiguousCommand_IsReported()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"re\n" +        // recall vs remove
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("is ambiguous", text);
	}

	[Fact]
	public void Score_ShowsCharacterSummary()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"score\n" +
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("Aragorn", text);
		Assert.Contains("Warrior, level 1", text);
		Assert.Contains("Hit points: 200/200 hp", text);
		Assert.Contains("Mana: 100/100 ma", text);
		Assert.Contains("Moves: 150/150 mv", text);
		// 200 hp at 5% per minute is +10/min, doubled out of combat by the peace multiplier.
		Assert.Contains("(+20/min)", text);
		Assert.Contains("Account", text);
		Assert.Contains("Name: hero", text);
		// One line per attack under an "Attacks" heading (the fixture warrior is unarmed).
		Assert.Contains("Attacks", text);
		Assert.Contains("punch 1-4", text);
	}

	[Fact]
	public void Wear_EquipsCarriedItemAndRemove_PutsItBack()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"wear cap\n" +
			"equipment\n" +
			"remove cap\n" +
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("You place a leather cap on your head.", text);
		Assert.Contains("You take off a leather cap.", text);
	}

	[Fact]
	public void EquipmentCommand_ListsWornItems()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"equipment\n" +
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("Equipment", text);
		Assert.Contains("head", text);
		Assert.Contains("an iron helm", text);
		// Unworn slots are still listed, marked empty.
		Assert.Contains("weapon", text);
		Assert.Contains("(empty)", text);
	}

	[Fact]
	public void InventoryCommand_ListsCarriedItems()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"inv\n" +
			"quit\n" +
			"q\nq\n");

		var text = AbarimMUD.Console.Ansi.Strip(output);
		Assert.Contains("Inventory", text);
		Assert.Contains("a healing potion", text);
	}

	[Fact]
	public void Prompt_ShowsMaxStatsAfterEachCommand()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n");

		// A level 1 warrior: 200 hp, 100 mana, 150 moves.
		Assert.Contains("200hp 100ma 150mv ->", output);
	}

	[Fact]
	public void Prompt_ShownForEmptyCommand()
	{
		var (_, first, _) = CreateGameWithTwoPlayers();
		var (session, connection) = StartSession();
		session.EnterGameplay(first, returnToMenu: false);

		var before = connection.Output.Length;
		session.Process(string.Empty);

		var added = connection.Output[before..];
		Assert.Contains("->", added);
		Assert.DoesNotContain("Unknown command", added);

		session.Disconnect();
	}

	[Fact]
	public void Prompt_ShowsMaxStatsThatScaleWithLevel()
	{
		var player = new Player
		{
			Name = "Aragorn",
			Account = new Account { Name = "acct" },
			Level = 3,
			Class = new PlayerClass
			{
				Id = "warrior",
				StartingHitpoints = 30,
				StartingMana = 10,
				StartingMoves = 90,
				HitpointsPerLevel = 12,
				ManaPerLevel = 5,
				MovesPerLevel = 8,
			},
		};
		var instance = player;
		instance.MoveTo(_game.GetStartingRoom());

		Assert.Equal(54, instance.MaxHitpoints);
		Assert.Equal(20, instance.MaxMana);
		Assert.Equal(106, instance.MaxMoves);
	}

	[Fact]
	public void Prompt_IsColoredWhenSupported()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: true);

		// The prompt colors each number green and its unit white.
		Assert.Contains("\u001b[32m200\u001b[0m\u001b[37mhp\u001b[0m", output);
		Assert.Contains("\u001b[32m100\u001b[0m\u001b[37mma\u001b[0m", output);
		Assert.Contains("\u001b[32m150\u001b[0m\u001b[37mmv\u001b[0m", output);
	}

	[Fact]
	public void Recall_TeleportsToStartingRoomAndSpendsMana()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\n" +
			"recall\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("You go east.", output);
		Assert.Contains("The world blurs, and unseen hands draw you back to where your journey began.", output);
		// 100 mana minus the 35 mana cost.
		Assert.Contains("200hp 65ma 150mv ->", output);
		// After recall the spawn room is shown again, so Meadow appears after Forest.
		Assert.True(output.LastIndexOf("Meadow") > output.LastIndexOf("Forest"));
	}

	[Fact]
	public void Recall_RefusedWithoutEnoughMana()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\nrecall\n" +
			"east\nrecall\n" +
			"east\nrecall\n" +
			"quit\n" +
			"q\nq\n");

		// Two recalls cost 70 mana (100 -> 30); the third cannot be paid.
		Assert.Contains(
			"Your power is too spent to be recalled: it costs 35 mana, and you have but 30.",
			AbarimMUD.Console.Ansi.Strip(output));
		Assert.Contains("200hp 30ma 150mv ->", output);
	}

	[Fact]
	public void Prompt_FollowsExternalMessages()
	{
		var (_, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		firstSession.Process("gossip hi there");

		// The recipient's gossip line is immediately followed by their prompt.
		var lines = secondConn.Output.Split('\n');
		var gossipIndex = Array.IndexOf(lines, "Aragorn gossips, 'hi there'");
		Assert.True(gossipIndex >= 0, $"Recipient should see the gossip. Output:\n{secondConn.Output}");
		Assert.EndsWith("->", lines[gossipIndex + 1]);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void SendExternalBatch_CanSkipThePrompt()
	{
		var (_, first, _) = CreateGameWithTwoPlayers();
		var (session, connection) = StartSession();
		session.EnterGameplay(first, returnToMenu: false);

		var before = connection.Output.Length;
		session.SendExternalBatch(new[] { "hello" }, prompt: false);
		var withoutPrompt = connection.Output[before..];
		Assert.Contains("hello", withoutPrompt);
		Assert.DoesNotContain("->", withoutPrompt);

		before = connection.Output.Length;
		session.SendExternalBatch(new[] { "world" }, prompt: true);
		var withPrompt = connection.Output[before..];
		Assert.Contains("world", withPrompt);
		Assert.Contains("->", withPrompt);

		session.Disconnect();
	}

	[Fact]
	public void CreatePlayerDeclinedAtConfirmationCreatesNothing()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\nn\n" +
			"q\nq\n");

		Assert.Contains("Player creation cancelled.", output);
		Assert.DoesNotContain("Player 'Aragorn' created", output);
		Assert.False(_game.TryGetPlayer("Aragorn", out _));
	}

	[Fact]
	public void CreatePlayer_RepeatedNameIsReportedRightAfterTheName()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"2\nAragorn\nBoromir\nm\n1\nn\n" +
			"q\nq\n");

		Assert.Contains("A player named 'Aragorn' already exists.", output);
	}

	[Fact]
	public void QuitFromWelcomeEndsSession()
	{
		var output = Run("q\n");

		Assert.Contains("Goodbye.", output);
	}

	[Fact]
	public void LoginWithWrongPasswordIsRejected()
	{
		var output = Run("2\nhero\nsecret\nsecret\nq\n1\nhero\nwrong\nq\n");

		Assert.Contains("Invalid account name or password.", output);
	}

	[Fact]
	public void RoomDisplay_DoesNotListThePlayerThemselves()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Meadow", output);
		Assert.DoesNotContain("Aragorn is here", output);
	}

	[Fact]
	public void RoomDisplay_ColorsOutputWhenSupported()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"quit\n" +
			"q\nq\n",
			supportsColor: true);

		Assert.Contains("\u001b[", output);
	}

	[Fact]
	public void BlockedMoveReportsNoExit()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"west\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("You can't go west from here.", output);
	}

	[Fact]
	public void Help_ListsAvailableCommands()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"help\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Available commands:", output);
		Assert.Contains("north (n)", output);
		Assert.Contains("look (l)", output);
		Assert.Contains("quit", output);
	}

	[Fact]
	public void UnknownCommand_PointsToHelp()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"dance\n" +
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Type 'help' for a list of commands.", output);
	}

	[Fact]
	public void ShortenedExactOnlyCommand_SuggestsTypingItInFull()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"qui\n" +      // quit must be typed in full
			"quit\n" +
			"q\nq\n");

		Assert.Contains("Did you mean 'quit'? Type it in full.", output);
	}

	[Fact]
	public void Look_RepeatsCurrentRoom()
	{
		var output = Run(
			"2\nhero\nsecret\nsecret\n" +
			"2\nAragorn\nm\n1\ny\n" +
			"1\n1\n" +
			"east\n" +
			"look\n" +
			"quit\n" +
			"q\nq\n");

		var forestCount = output.Split("Forest").Length - 1;
		Assert.True(forestCount >= 2, $"Expected Forest at least twice, found {forestCount}.");
	}

	[Fact]
	public void RoomDisplay_ListsOtherPlayersInTheSameRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, _) = StartSession();

		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		// The first player looks again after the second has entered.
		firstSession.Process("look");

		Assert.Contains("Legolas is here.", firstConn.Output);
		Assert.DoesNotContain("Aragorn is here.", firstConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void EndGameplay_RemovesPlayerFromRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		var (secondSession, secondConn) = StartSession();

		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);
		firstSession.EndGameplay();

		var before = secondConn.Output.Length;
		secondSession.Process("look");
		var lookOutput = secondConn.Output[before..];

		secondSession.Disconnect();
		firstSession.Disconnect();

		Assert.DoesNotContain("Aragorn is here.", lookOutput);
		Assert.Contains("Meadow", lookOutput);
	}

	[Fact]
	public void Moving_AnnouncesLeavesAndArrivesToTheRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		var (secondSession, secondConn) = StartSession();

		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		// Aragorn (first) walks east into the Forest; Legolas (second) stays in the Meadow.
		firstSession.Process("east");

		// Legolas sees Aragorn leave to the east.
		Assert.Contains("Aragorn leaves east.", secondConn.Output);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void Moving_DoesNotAnnounceLeavingToTheMover()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		firstSession.Process("east");

		Assert.DoesNotContain("Aragorn leaves", firstConn.Output);
		Assert.Contains("You go east.", firstConn.Output);

		firstSession.Disconnect();
	}

	[Fact]
	public void Moving_AnnouncesArrivalToTheDestinationRoom()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		var (secondSession, secondConn) = StartSession();

		firstSession.EnterGameplay(first, returnToMenu: false);

		// Move Legolas into the Forest first, then have Aragorn arrive there.
		secondSession.EnterGameplay(second, returnToMenu: false);
		secondSession.Process("east");

		var before = secondConn.Output.Length;
		firstSession.Process("east");

		var arrival = secondConn.Output[before..];
		Assert.Contains("Aragorn arrives from west.", arrival);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void Start_FallsBackToLoginWhenDefaultPlayerAlreadyInGame()
	{
		var (game, first, _) = CreateGameWithTwoPlayers(defaultPlayer: "Aragorn");
		var (firstSession, _) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		var (secondSession, secondConn) = StartSession();
		secondSession.Start();

		// Instead of silently taking over, the new connection gets the normal login menu.
		Assert.Contains("== AbarimMUD ==", secondConn.Output);
		Assert.DoesNotContain("Entering the world as Aragorn.", secondConn.Output);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void SelectingPlayerAlreadyInGame_AsksBeforeReconnecting()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		var (secondSession, secondConn) = StartSession();
		EnterMainMenu(secondSession);
		secondSession.Process("1");   // Play an existing player
		secondSession.Process("1");   // Choose Aragorn

		Assert.Contains("Aragorn is already in the game.", secondConn.Output);
		Assert.Contains("Reconnect", secondConn.Output);
		Assert.True(firstSession.IsActive);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void PlayerList_MarksPlayersAlreadyInGame()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		var (secondSession, secondConn) = StartSession();
		EnterMainMenu(secondSession);
		secondSession.Process("1");   // Play an existing player -> player list

		var output = secondConn.Output;
		var aragornLine = output.Split('\n').Single(l => l.Contains("Aragorn"));
		var legolasLine = output.Split('\n').Single(l => l.Contains("Legolas"));

		Assert.Contains("in game", aragornLine);   // Aragorn is playing
		Assert.DoesNotContain("in game", legolasLine);   // Legolas is not

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void DecliningReconnect_LeavesExistingSessionUntouched()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		var (secondSession, secondConn) = StartSession();
		EnterMainMenu(secondSession);
		secondSession.Process("1");
		secondSession.Process("1");
		secondSession.Process("n");

		Assert.True(firstSession.IsActive);
		Assert.Same(firstSession, first.Session);
		Assert.Contains("== Main menu", secondConn.Output);
		Assert.DoesNotContain("Your connection was replaced", firstConn.Output);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void AcceptingReconnect_KicksOldSessionAndTakesOver()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		var (secondSession, secondConn) = StartSession();
		EnterMainMenu(secondSession);
		secondSession.Process("1");
		secondSession.Process("1");
		secondSession.Process("y");

		// The old connection is told it was replaced and is no longer active.
		Assert.False(firstSession.IsActive);
		Assert.Contains("Your connection was replaced", firstConn.Output);

		// The new session now controls the player and is in the world.
		Assert.Same(secondSession, first.Session);
		Assert.Contains("Meadow", secondConn.Output);

		// The replaced session's cleanup must not remove the player from the world.
		firstSession.Disconnect();
		Assert.Same(first, Assert.Single(game.GetRoomPlayers(game.GetStartingRoom())));

		secondSession.Disconnect();
	}

	[Fact]
	public void Reconnect_KeepsPlayerCurrentRoom()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		// Walk east into the Forest.
		firstSession.Process("east");
		Assert.Equal(2, game.FindPlayerInstance(first)!.CurrentRoom.Id);

		// Reconnect and take over.
		var (secondSession, secondConn) = StartSession();
		EnterMainMenu(secondSession);
		secondSession.Process("1");
		secondSession.Process("1");
		secondSession.Process("y");

		// The new session resumes in the Forest, not back at the starting Meadow.
		Assert.Equal(2, secondSession.CurrentRoom!.Id);
		Assert.Equal(2, game.FindPlayerInstance(first)!.CurrentRoom.Id);
		Assert.Contains("Forest", secondConn.Output);
		Assert.DoesNotContain("Meadow", secondConn.Output);

		secondSession.Disconnect();
		firstSession.Disconnect();
	}

	private void EnterMainMenu(AbarimMUD.Console.GameSession session)
	{
		var account = new Account { Name = "acct" };
		session.Account = account;
		session.CurrentHandler = new AbarimMUD.Console.MainMenuHandler(session);
	}

	[Fact]
	public void Force_SendsOutputToTheTargetNotTheCaller()
	{
		var account = new Account { Name = "acct" };
		account.SetPassword("secret");
		var builder = new Player { Name = "Rds", Account = account, Role = Role.Builder };
		var target = new Player { Name = "Aragorn", Account = account, Role = Role.Player };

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
						Name = "Meadow",
						Description = "A grassy meadow.",
						Exits = { [Direction.East] = new Room { Id = 2 } },
					},
					new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
				},
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { account },
			new[] { builder, target });
		GameContext.Game = game;

		var (builderSession, builderConn) = StartSession();
		var (targetSession, targetConn) = StartSession();
		builderSession.EnterGameplay(builder, returnToMenu: false);
		targetSession.EnterGameplay(target, returnToMenu: false);

		builderSession.Process("force aragorn east");

		// The target is told it was forced and sees the resulting room.
		Assert.Contains("Rds forced you to 'east'.", targetConn.Output);
		Assert.Contains("Forest", targetConn.Output);
		Assert.Equal(2, targetSession.CurrentRoom!.Id);

		// The caller is told what happened, but does not see the forced command's output.
		Assert.Contains("You forced Aragorn to do 'east'.", builderConn.Output);
		Assert.DoesNotContain("forced you", builderConn.Output);
		Assert.DoesNotContain("Forest", builderConn.Output);

		builderSession.Disconnect();
		targetSession.Disconnect();
	}

	private (Game Game, Player First, Player Second) CreateGameWithTwoPlayers(string? defaultPlayer = null)
	{
		var account = new Account { Name = "acct" };
		account.SetPassword("secret");
		var first = new Player { Name = "Aragorn", Account = account };
		var second = new Player { Name = "Legolas", Account = account };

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
						Name = "Meadow",
						Description = "A grassy meadow.",
						Exits = { [Direction.East] = new Room { Id = 2 } },
					},
					new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
				},
			},
		});

		var game = new Game(
			world,
			new GameSettings
			{
				StartingRoom = new Room { Id = 1 },
				DefaultPlayer = defaultPlayer is null
					? null
					: new Player { Name = defaultPlayer },
			},
			new[] { account },
			new[] { first, second });

		GameContext.Game = game;
		return (game, first, second);
	}

	private (AbarimMUD.Console.GameSession Session, ScriptedConnection Connection) StartSession()
	{
		var connection = new ScriptedConnection(Array.Empty<string>());
		var session = new AbarimMUD.Console.GameSession(connection);
		return (session, connection);
	}

	private (AbarimMUD.Console.GameSession Session, ScriptedConnection Connection) StartSession(string address)
	{
		var connection = new ScriptedConnection(Array.Empty<string>());
		var session = new AbarimMUD.Console.GameSession(connection, address);
		return (session, connection);
	}

	private Game CreateGameWithBuilderAndPlayer(out Player builder, out Player plain)
	{
		var account = new Account { Name = "acct" };
		account.SetPassword("secret");
		builder = new Player { Name = "Rds", Account = account, Role = Role.Builder };
		plain = new Player { Name = "Aragorn", Account = account, Role = Role.Player };

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Meadow", Description = "A grassy meadow." } },
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			new[] { account },
			new[] { builder, plain });

		GameContext.Game = game;
		return game;
	}

	[Fact]
	public void EnterGameplay_NotifiesStaffWithIpAddress()
	{
		var game = CreateGameWithBuilderAndPlayer(out var builder, out var plain);
		var (builderSession, builderConn) = StartSession("10.0.0.1");
		var (plainSession, _) = StartSession("1.2.3.4");

		builderSession.EnterGameplay(builder, returnToMenu: false);
		plainSession.EnterGameplay(plain, returnToMenu: false);

		Assert.Contains("Aragorn has entered the game from 1.2.3.4.", builderConn.Output);

		builderSession.Disconnect();
		plainSession.Disconnect();
	}

	[Fact]
	public void EnterGameplay_DoesNotNotifyOrdinaryPlayers()
	{
		var game = CreateGameWithBuilderAndPlayer(out var builder, out var plain);
		var (builderSession, _) = StartSession("10.0.0.1");
		var (plainSession, plainConn) = StartSession("1.2.3.4");

		builderSession.EnterGameplay(builder, returnToMenu: false);
		plainSession.EnterGameplay(plain, returnToMenu: false);

		Assert.DoesNotContain("has entered the game", plainConn.Output);

		builderSession.Disconnect();
		plainSession.Disconnect();
	}

	[Fact]
	public void EndGameplay_NotifiesStaffOfLogoutWithIpAddress()
	{
		var game = CreateGameWithBuilderAndPlayer(out var builder, out var plain);
		var (builderSession, builderConn) = StartSession("10.0.0.1");
		var (plainSession, _) = StartSession("1.2.3.4");

		builderSession.EnterGameplay(builder, returnToMenu: false);
		plainSession.EnterGameplay(plain, returnToMenu: false);
		plainSession.Disconnect("left the game");

		Assert.Contains("Aragorn has left the game from 1.2.3.4.", builderConn.Output);

		builderSession.Disconnect();
	}

	[Fact]
	public void Disconnect_NotifiesStaffOfLostLink()
	{
		var game = CreateGameWithBuilderAndPlayer(out var builder, out var plain);
		var (builderSession, builderConn) = StartSession("10.0.0.1");
		var (plainSession, _) = StartSession("1.2.3.4");

		builderSession.EnterGameplay(builder, returnToMenu: false);
		plainSession.EnterGameplay(plain, returnToMenu: false);
		plainSession.Disconnect("lost link");

		Assert.Contains("Aragorn has lost link from 1.2.3.4.", builderConn.Output);

		builderSession.Disconnect();
	}

	[Fact]
	public void EnterGameplay_NotifiesStaffOfReconnect()
	{
		var game = CreateGameWithBuilderAndPlayer(out var builder, out var plain);
		var (builderSession, builderConn) = StartSession("10.0.0.1");

		builderSession.EnterGameplay(builder, returnToMenu: false);

		// First connection: "entered the game"; second: "reconnected".
		var (first, _) = StartSession("1.2.3.4");
		first.EnterGameplay(plain, returnToMenu: false);
		first.Kick("replaced");

		var (second, _) = StartSession("5.6.7.8");
		second.EnterGameplay(plain, returnToMenu: false);

		Assert.Contains("Aragorn has reconnected from 5.6.7.8.", builderConn.Output);

		second.Disconnect();
		first.Disconnect();
		builderSession.Disconnect();
	}

	[Fact]
	public void Say_ReachesEveryoneInTheRoomButNotTheSpeaker()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		firstSession.Process("say hello, room dwellers");

		Assert.Contains("You say, 'hello, room dwellers'", firstConn.Output);
		Assert.Contains("Aragorn says, 'hello, room dwellers'", secondConn.Output);
		Assert.DoesNotContain("Aragorn says", firstConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void Say_ColorsTheMessageWhenTheRecipientSupportsColor()
	{
		var (_, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		var coloredConnection = new ScriptedConnection(Array.Empty<string>(), supportsColor: true);
		var coloredSession = new AbarimMUD.Console.GameSession(coloredConnection);
		firstSession.EnterGameplay(first, returnToMenu: false);
		coloredSession.EnterGameplay(second, returnToMenu: false);

		firstSession.Process("say hi");

		// Name bold cyan, message cyan.
		Assert.Contains("\u001b[1;36mAragorn\u001b[0m says, \u001b[36m'hi'\u001b[0m", coloredConnection.Output);

		coloredSession.Disconnect();
		firstSession.Disconnect();
	}

	[Fact]
	public void Say_DoesNotReachPlayersInOtherRooms()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		// Legolas walks east into the Forest, so he should not hear the Meadow.
		secondSession.Process("east");
		var before = secondConn.Output.Length;
		firstSession.Process("say only in the meadow");

		Assert.DoesNotContain("only in the meadow", secondConn.Output[before..]);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void Tell_ReachesOnlyTheTarget()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		firstSession.Process("tell legolas how are you?");

		Assert.Contains("Aragorn tells you, 'how are you?'", secondConn.Output);
		Assert.Contains("You tell Legolas, 'how are you?'", firstConn.Output);
		Assert.DoesNotContain("tells you", firstConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void Tell_WorksAcrossRooms()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, _) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		secondSession.Process("east");
		firstSession.Process("tell legolas hi");

		Assert.Contains("Aragorn tells you, 'hi'", secondConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void Gossip_ReachesEveryPlayerInTheGame()
	{
		var (game, first, second) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		var (secondSession, secondConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);
		secondSession.EnterGameplay(second, returnToMenu: false);

		// Move Legolas to another room; gossip should still reach him.
		secondSession.Process("east");
		firstSession.Process("gossip hello, MUD");

		Assert.Contains("You gossip, 'hello, MUD'", firstConn.Output);
		Assert.Contains("Aragorn gossips, 'hello, MUD'", secondConn.Output);

		firstSession.Disconnect();
		secondSession.Disconnect();
	}

	[Fact]
	public void Tell_UnknownPlayerIsReported()
	{
		var (game, first, _) = CreateGameWithTwoPlayers();
		var (firstSession, firstConn) = StartSession();
		firstSession.EnterGameplay(first, returnToMenu: false);

		firstSession.Process("tell nobody hi");

		Assert.Contains("You do not see that player in the game.", firstConn.Output);

		firstSession.Disconnect();
	}
}
