using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class StrikeCommandTests
{
	private static Game CreateGame()
	{
		var room = new Room { Id = 1, Name = "Room", Description = "A room." };
		var guard = new Mobile
		{
			Id = "guard",
			ShortName = "a guard",
			Description = "A guard.",
			Keywords = { "guard" },
			Level = 1,
			Hitpoints = 300,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
		};
		room.AddMobileSpawn("guard");

		var strike = new Ability
		{
			Id = "strike",
			Name = "Strike",
			Description = "A strike.",
			Type = AbilityType.Physical,
			Flags = AbilityFlags.Offensive | AbilityFlags.FightSkill,
			ManaCost = 0,
			MvCost = 0,
			CommandLagInMs = 3000,
			MissToUser = "You miss.",
			MissToRoom = "{user.Name} misses.",
			HitToUser = "You hit for {damage}.",
			HitToRoom = "{user.Name} hits for {damage}.",
			KillToUser = "You kill {target.Name}.",
			KillToRoom = "{user.Name} kills {target.Name}.",
		};

		var skill = new Skill
		{
			Id = "deathtouch",
			Name = "Deathtouch",
			Description = "Deathtouch training.",
			Class = new PlayerClass { Id = "monk" },
			Levels =
			{
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2, [new Ability { Id = "strike" }] = 1 } },
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2 } },
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2, [new Ability { Id = "strike" }] = 1 } },
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2 } },
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2, [new Ability { Id = "strike" }] = 1 } },
			},
		};

		var monk = new PlayerClass
		{
			Id = "monk",
			Name = "Monk",
			Description = "A monk.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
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
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { guard },
			new[] { monk },
			Array.Empty<Item>(),
			new[] { skill },
			new[] { strike, new Ability { Id = "deathtouch", Name = "Deathtouch", Description = "A deathtouch.", Type = AbilityType.Physical } },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		GameContext.Game = game;
		return game;
	}

	private static Player AddPlayer(Game game, int deathtouchLevel = 1)
	{
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["monk"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		player.Skills.Add(new PlayerSkill(game.Skills["deathtouch"], deathtouchLevel));
		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"strike",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			_ => { });

	private static Item CreateWeapon() => new()
	{
		Id = "dagger",
		ShortName = "a dagger",
		Description = "A dagger.",
		Keywords = { "dagger" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Stab,
		DamageRange = new ValueRange(2, 4),
	};

	[Fact]
	public void Strike_Unarmed_StartsTheFightWithoutSpendingAnything()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var movesBefore = player.CurrentMoves;
		var manaBefore = player.CurrentMana;

		new StrikeCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		Assert.Equal(movesBefore, player.CurrentMoves);
		Assert.Equal(manaBefore, player.CurrentMana);
	}

	[Fact]
	public void Strike_StartsItsCommandLag()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var context = CreateContext(player, "guard");

		new StrikeCommand().Execute(context);

		Assert.Equal(TimeSpan.FromSeconds(3), context.CommandLag);
	}

	[Fact]
	public void Strike_RequiresEmptyHands()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon()));

		new StrikeCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Strike_PowerGrowsWithDeathtouchLevels()
	{
		var game = CreateGame();
		var strike = game.Abilities["strike"];

		var level1 = AddPlayer(game, 1);
		Assert.Equal(1, level1.KnownAbilities[strike]);

		var level2 = AddPlayer(game, 2);
		Assert.Equal(1, level2.KnownAbilities[strike]);

		var level3 = AddPlayer(game, 3);
		Assert.Equal(2, level3.KnownAbilities[strike]);

		var level5 = AddPlayer(game, 5);
		Assert.Equal(3, level5.KnownAbilities[strike]);
	}

	[Fact]
	public void PlayerUtilityActivity_ShowsTheStatusPromptAfterAnAutomaticStrike()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-strike-prompt-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);

		GameSession? session = null;
		try
		{
			GameContext.Store = new AbarimMUD.Data.GameStore(dataDirectory);
			var game = CreateGame();
			var player = AddPlayer(game);
			var output = new StringWriter();
			session = new GameSession(new TextConnection(new StringReader(""), output));
			session.EnterGameplay(player, returnToMenu: false);
			player.FightSkill = game.Abilities["strike"];
			var guard = game.MobileInstances.Single();
			game.StartFight(player, guard);
			output.GetStringBuilder().Clear();

			new PlayerUtilityActivity().Run();

			Assert.Contains("->", output.ToString());
		}
		finally
		{
			session?.Log?.Dispose();
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}
}
