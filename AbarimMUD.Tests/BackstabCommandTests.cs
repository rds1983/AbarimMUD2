using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class BackstabCommandTests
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

		var backstab = new Ability
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "A backstab.",
			Type = AbilityType.Physical,
			Flags = AbilityFlags.Offensive | AbilityFlags.TargetFullHp | AbilityFlags.NotFighting,
			MvCost = 20,
			MissToUser = "You miss.",
			MissToRoom = "{user.Name} misses.",
			HitToUser = "You hit for {damage}.",
			HitToRoom = "{user.Name} hits for {damage}.",
			KillToUser = "You kill {target.Name}.",
			KillToRoom = "{user.Name} kills {target.Name}.",
		};

		var backstabSkill = new Skill
		{
			Id = "backstab",
			Name = "Backstab",
			Description = "Backstab training.",
			Class = new PlayerClass { Id = "rogue" },
			Levels =
			{
				new SkillLevel
				{
					Modifiers = { [ModifierType.BackstabCount] = 1 },
					Abilities = { [new Ability { Id = "backstab" }] = 2 },
				},
				new SkillLevel { Abilities = { [new Ability { Id = "backstab" }] = 2 } },
				new SkillLevel
				{
					Modifiers = { [ModifierType.BackstabCount] = 1 },
					Abilities = { [new Ability { Id = "backstab" }] = 2 },
				},
				new SkillLevel { Abilities = { [new Ability { Id = "backstab" }] = 2 } },
				new SkillLevel { Abilities = { [new Ability { Id = "backstab" }] = 2 } },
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
			new[] { backstabSkill },
			new[] { backstab },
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
			Class = game.PlayerClasses["rogue"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		player.Skills.Add(new PlayerSkill(game.Skills["backstab"], 3));
		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"backstab",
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
	public void Backstab_WithAStabWeapon_StartsTheFightAndSpendsMoves()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon(ItemFlags.Stab)));
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		// The cost is paid once per attempt, and this rogue gets two backstab attempts.
		Assert.Equal(movesBefore - (20 * player.CreatureStats.BackstabCount), player.CurrentMoves);
	}

	[Fact]
	public void Backstab_RefusesWithoutAStabWeapon()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		player.Equip(new ItemInstance(CreateWeapon(ItemFlags.None)));
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal(movesBefore, player.CurrentMoves);
	}
}
