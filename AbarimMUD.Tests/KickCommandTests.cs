using AbarimMUD.Activities;
using AbarimMUD.Combat;
using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class KickCommandTests
{
	private static Game CreateGame(
		AbilityFlags flags = AbilityFlags.Offensive | AbilityFlags.FightSkill,
		int mvCost = 0)
	{
		var room = new Room { Id = 1, Name = "Room", Description = "A room." };
		var guard = new Mobile
		{
			Id = "guard",
			ShortName = "a guard",
			Description = "A guard.",
			Keywords = { "guard" },
			Level = 1,
			Hitpoints = 100,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 2 } },
		};
		room.AddMobileSpawn("guard");

		var kick = new Ability
		{
			Id = "kick",
			Name = "Kick",
			Description = "A kick.",
			Type = AbilityType.Physical,
			Flags = flags,
			MvCost = mvCost,
			MissToUser = "You miss.",
			MissToRoom = "{user.Name} misses.",
			HitToUser = "You hit for {damage}.",
			HitToRoom = "{user.Name} hits for {damage}.",
			KillToUser = "You kill {target.Name}.",
			KillToRoom = "{user.Name} kills {target.Name}.",
			CommandLagInMs = 3000,
		};

		var melee = new Skill
		{
			Id = "melee",
			Name = "Melee",
			Description = "Melee training.",
			Class = new PlayerClass { Id = "warrior" },
			Levels =
			{
				new SkillLevel
				{
					Abilities = { [new Ability { Id = "kick" }] = 5 },
				},
			},
		};

		var warrior = new PlayerClass
		{
			Id = "warrior",
			Name = "Warrior",
			Description = "A warrior.",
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
			new[] { warrior },
			Array.Empty<Item>(),
			new[] { melee },
			new[] { kick },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		GameContext.Game = game;
		return game;
	}

	private static Player AddPlayer(Game game, bool trainMelee = true)
	{
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["warrior"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());

		if (trainMelee)
			player.Skills.Add(new PlayerSkill(game.Skills["melee"], 1));

		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"kick",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			_ => { });

	[Fact]
	public void OptionsCommand_FightSkill_SetsAndClearsTheFightSkill()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var kick = game.Abilities["kick"];

		new OptionsCommand().Execute(CreateContext(player, "fightskill kick"));
		Assert.Same(kick, player.FightSkill);

		new OptionsCommand().Execute(CreateContext(player, "fightskill off"));
		Assert.Null(player.FightSkill);
	}

	[Fact]
	public void OptionsCommand_FightSkill_RejectsAnAbilityWithoutTheFightSkillFlag()
	{
		var game = CreateGame(flags: AbilityFlags.Offensive);
		var player = AddPlayer(game);

		new OptionsCommand().Execute(CreateContext(player, "fightskill kick"));

		Assert.Null(player.FightSkill);
	}

	[Fact]
	public void OptionsCommand_FightSkill_RejectsAnUnknownAbility()
	{
		var game = CreateGame();
		var player = AddPlayer(game);

		new OptionsCommand().Execute(CreateContext(player, "fightskill dance"));

		Assert.Null(player.FightSkill);
	}

	[Fact]
	public void OptionsCommand_FightSkill_SavesThePlayer()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-options-fightskill-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);

		try
		{
			GameContext.Store = new GameStore(dataDirectory);
			var game = CreateGame();
			var player = AddPlayer(game);

			new OptionsCommand().Execute(CreateContext(player, "fightskill kick"));

			var path = AccountPaths.GetPlayerFilePath(
				dataDirectory, player.Account.Name, player.Name);
			Assert.True(File.Exists(path));
			Assert.Contains("fightSkill", File.ReadAllText(path));
		}
		finally
		{
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}

	[Fact]
	public void Kick_RefusesTargetFullHpAbilityOnAWoundedTarget()
	{
		var game = CreateGame(flags: AbilityFlags.Offensive | AbilityFlags.TargetFullHp, mvCost: 5);
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		guard.TakeDamage(10);
		var movesBefore = player.CurrentMoves;

		new KickCommand().Execute(CreateContext(player, "guard"));

		Assert.Empty(game.Fights);
		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void PlayerUtilityActivity_RespectsTargetFullHp()
	{
		var game = CreateGame(
			flags: AbilityFlags.Offensive | AbilityFlags.FightSkill | AbilityFlags.TargetFullHp,
			mvCost: 5);
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		game.StartFight(player, guard);
		guard.TakeDamage(10);
		player.FightSkill = game.Abilities["kick"];
		var movesBefore = player.CurrentMoves;

		new PlayerUtilityActivity().Run();

		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void PlayerUtilityActivity_RespectsNotFighting()
	{
		var game = CreateGame(
			flags: AbilityFlags.Offensive | AbilityFlags.FightSkill | AbilityFlags.NotFighting,
			mvCost: 5);
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		game.StartFight(player, guard);
		player.FightSkill = game.Abilities["kick"];
		var movesBefore = player.CurrentMoves;

		new PlayerUtilityActivity().Run();

		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void PlayerUtilityActivity_UsesTheChosenAbility()
	{
		var game = CreateGame(mvCost: 5);
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		game.StartFight(player, guard);
		player.FightSkill = game.Abilities["kick"];
		var movesBefore = player.CurrentMoves;

		new PlayerUtilityActivity().Run();

		Assert.Equal(movesBefore - 5, player.CurrentMoves);
		Assert.True(guard.CurrentHitpoints <= guard.MaxHitpoints);
	}

	[Fact]
	public void PlayerUtilityActivity_SpendsTheCostsAndStrikes()
	{
		var game = CreateGame(mvCost: 5);
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		game.StartFight(player, guard);
		player.FightSkill = game.Abilities["kick"];
		var movesBefore = player.CurrentMoves;

		new PlayerUtilityActivity().Run();

		Assert.Equal(movesBefore - 5, player.CurrentMoves);
		Assert.True(guard.CurrentHitpoints <= guard.MaxHitpoints);
	}

	[Fact]
	public void Kick_RefusesAPrimeAbilityOfAnotherClass()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		game.Abilities["kick"].Class = new PlayerClass { Id = "mage" };

		new KickCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Kick_AllowsAPrimeAbilityOfThePlayersClass()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		game.Abilities["kick"].Class = player.Class;

		new KickCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
	}

	[Fact]
	public void Kick_WithoutTargetWhenNotFightingStartsNothing()
	{
		var game = CreateGame();
		var player = AddPlayer(game);

		new KickCommand().Execute(CreateContext(player, ""));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Kick_WithTargetStartsAFight()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		var context = CreateContext(player, "guard");

		new KickCommand().Execute(context);

		Assert.True(player.IsFighting);
		var fight = Assert.Single(game.Fights);
		Assert.Contains(player, fight.AttackerSide);
		Assert.Contains(guard, fight.DefenderSide);
		Assert.Equal(TimeSpan.FromSeconds(3), context.CommandLag);
	}

	[Fact]
	public void Kick_WhileFightingUsesTheCurrentOpponent()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var guard = game.MobileInstances.Single();
		var fight = game.StartFight(player, guard);
		var before = guard.CurrentHitpoints;

		new KickCommand().Execute(CreateContext(player, ""));

		Assert.Same(fight, player.ActiveFight);
		Assert.Single(game.Fights);
		Assert.True(guard.CurrentHitpoints <= before);
	}

	[Fact]
	public void Kick_RefusesPlayerTargetsWhenPlayerKillingIsDisabled()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var other = new Player
		{
			Name = "Other",
			Account = new Account { Name = "other" },
			Class = game.PlayerClasses["warrior"],
		};
		game.AddPlayerInstance(other, game.GetStartingRoom());

		new KickCommand().Execute(CreateContext(player, "other"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal(other.MaxHitpoints, other.CurrentHitpoints);
	}

	[Fact]
	public void Kick_WithoutKnowingTheAbilityStartsNothing()
	{
		var game = CreateGame();
		var player = AddPlayer(game, trainMelee: false);

		new KickCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
	}
}
