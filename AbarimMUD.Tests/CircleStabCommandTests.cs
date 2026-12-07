using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class CircleStabCommandTests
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

		var circlestab = new Ability
		{
			Id = "circlestab",
			Name = "Circle Stab",
			Description = "A circle stab.",
			Type = AbilityType.Physical,
			Flags = AbilityFlags.Offensive | AbilityFlags.FightSkill | AbilityFlags.Stab,
			MvCost = 8,
			CommandLagInMs = 2000,
			MissToUser = "You miss.",
			MissToRoom = "{user.Name} misses.",
			HitToUser = "You hit for {damage}.",
			HitToRoom = "{user.Name} hits for {damage}.",
			KillToUser = "You kill {target.Name}.",
			KillToRoom = "{user.Name} kills {target.Name}.",
		};

		var skill = new Skill
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "Backstab training.",
			Class = new PlayerClass { Id = "rogue" },
			Levels =
			{
				new SkillLevel { Abilities = { [new Ability { Id = "circlestab" }] = 3 } },
			},
		};

		var rogue = new PlayerClass
		{
			Id = "rogue",
			Name = "Rogue",
			Description = "A rogue.",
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
			new[] { rogue },
			Array.Empty<Item>(),
			new[] { skill },
			new[] { circlestab });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		GameContext.Game = game;
		return game;
	}

	private static Player AddPlayer(Game game)
	{
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["rogue"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		player.Skills.Add(new PlayerSkill(game.Skills["backstab"], 1));
		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"circlestab",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			_ => { });

	private static Item CreateWeapon(ItemFlags flags) => new()
	{
		Id = "dagger",
		ShortName = "a dagger",
		Description = "A dagger.",
		Keywords = { "dagger" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Stab,
		DamageRange = new ValueRange(2, 4),
		Flags = flags,
	};

	[Fact]
	public void CircleStab_WithAStabWeapon_StartsTheFightAndSpendsMoves()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon(ItemFlags.Stab)));
		var movesBefore = player.CurrentMoves;

		new CircleStabCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		Assert.Equal(movesBefore - 8, player.CurrentMoves);
	}

	[Fact]
	public void CircleStab_StartsItsCommandLag()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon(ItemFlags.Stab)));
		var session = new GameSession(
			new TextConnection(new StringReader(""), new StringWriter()));
		player.Session = session;

		new CircleStabCommand().Execute(CreateContext(player, "guard"));

		Assert.True(session.IsCommandLagActive);
	}

	[Fact]
	public void CircleStab_RefusesWithoutAStabWeapon()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon(ItemFlags.None)));
		var movesBefore = player.CurrentMoves;

		new CircleStabCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal(movesBefore, player.CurrentMoves);
	}
}
