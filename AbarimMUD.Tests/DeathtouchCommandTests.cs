using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class DeathtouchCommandTests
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

		var deathtouch = new Ability
		{
			Id = "deathtouch",
			Name = "Deathtouch",
			Description = "A deathtouch.",
			Type = AbilityType.Physical,
			Flags = AbilityFlags.Offensive | AbilityFlags.TargetFullHp | AbilityFlags.NotFighting,
			MvCost = 20,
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
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2 } },
				new SkillLevel { Abilities = { [new Ability { Id = "deathtouch" }] = 2 } },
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
			new[] { deathtouch },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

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
			Class = game.PlayerClasses["monk"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		player.Skills.Add(new PlayerSkill(game.Skills["deathtouch"], 2));
		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"deathtouch",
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
	public void Deathtouch_Unarmed_StartsTheFightAndSpendsMoves()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var movesBefore = player.CurrentMoves;

		new DeathtouchCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		Assert.Equal(movesBefore - 20, player.CurrentMoves);
	}

	[Fact]
	public void Deathtouch_RequiresEmptyHands()
	{
		var game = CreateGame();
		var armed = AddPlayer(game);
		armed.Equip(new ItemInstance(CreateWeapon(ItemFlags.Stab)));
		var armedContext = CreateContext(armed, "guard");

		new DeathtouchCommand().Execute(armedContext);

		Assert.False(armed.IsFighting);
		Assert.Empty(game.Fights);
	}

	[Fact]
	public void Deathtouch_PowerGrowsWithSkillLevel()
	{
		var game = CreateGame();
		var ability = game.Abilities["deathtouch"];

		var level1 = AddPlayer(game);
		level1.Skills[0].Level = 1;
		Assert.Equal(2, level1.KnownAbilities[ability]);

		var level2 = AddPlayer(game);
		Assert.Equal(4, level2.KnownAbilities[ability]);
	}
}
