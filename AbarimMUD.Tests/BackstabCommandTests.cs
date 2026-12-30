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

	private static CommandContext CreateContext(
		Player player,
		string argument,
		string command = "backstab") =>
		new(
			player,
			command,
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

	private static Item CreateNonStabWeapon() => new()
	{
		Id = "sword",
		ShortName = "a sword",
		Description = "A sword.",
		Keywords = { "sword" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Slash,
		DamageRange = new ValueRange(3, 5),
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

	[Fact]
	public void Backstab_UsesConfiguredStabWeaponAndRestoresEquipment()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var sword = CreateNonStabWeapon();
		var dagger = CreateWeapon(ItemFlags.Stab);
		player.Equip(new ItemInstance(sword));
		player.Inventory.Add(new ItemInstance(dagger), 1);
		player.StabWeapon = "dagger";
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "guard"));

		Assert.True(player.IsFighting);
		Assert.Single(game.Fights);
		Assert.Equal("sword", player.Equipment.Weapon!.Definition.Id);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal("dagger", player.StabWeapon);
		Assert.Equal(movesBefore - (20 * player.CreatureStats.BackstabCount), player.CurrentMoves);
	}

	[Fact]
	public void Backstab_RefusesWhenConfiguredStabWeaponIsMissing()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var sword = CreateNonStabWeapon();
		player.Equip(new ItemInstance(sword));
		player.StabWeapon = "dagger";
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal("sword", player.Equipment.Weapon!.Definition.Id);
		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void Backstab_DoesNotSwapWeaponsWhenTargetIsNotAtFullHealth()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var sword = CreateNonStabWeapon();
		var dagger = CreateWeapon(ItemFlags.Stab);
		player.Equip(new ItemInstance(sword));
		player.Inventory.Add(new ItemInstance(dagger), 1);
		player.StabWeapon = "dagger";
		var guard = game.MobileInstances.Single();
		guard.TakeDamage(1);
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "guard"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal("sword", player.Equipment.Weapon!.Definition.Id);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void Backstab_DoesNotSwapWeaponsWhenTargetIsMissing()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var sword = CreateNonStabWeapon();
		var dagger = CreateWeapon(ItemFlags.Stab);
		player.Equip(new ItemInstance(sword));
		player.Inventory.Add(new ItemInstance(dagger), 1);
		player.StabWeapon = "dagger";
		var movesBefore = player.CurrentMoves;

		new BackstabCommand().Execute(CreateContext(player, "nobody"));

		Assert.False(player.IsFighting);
		Assert.Empty(game.Fights);
		Assert.Equal("sword", player.Equipment.Weapon!.Definition.Id);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(movesBefore, player.CurrentMoves);
	}

	[Fact]
	public void OptionsCommand_StabWeapon_SetsAndClearsStabWeapon()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var dagger = CreateWeapon(ItemFlags.Stab);
		player.Inventory.Add(new ItemInstance(dagger), 1);

		new OptionsCommand().Execute(CreateContext(player, "stabweapon dagger", "options"));
		Assert.Equal("dagger", player.StabWeapon);

		new OptionsCommand().Execute(CreateContext(player, "stabweapon off", "options"));
		Assert.Equal(string.Empty, player.StabWeapon);
	}

	[Fact]
	public void OptionsCommand_StabWeapon_RejectsUnknownAndNonStabWeapons()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var nonStab = CreateNonStabWeapon();
		player.Inventory.Add(new ItemInstance(nonStab), 1);

		new OptionsCommand().Execute(CreateContext(player, "stabweapon sword", "options"));
		Assert.Equal(string.Empty, player.StabWeapon);

		new OptionsCommand().Execute(CreateContext(player, "stabweapon dagger", "options"));
		Assert.Equal(string.Empty, player.StabWeapon);
	}

	[Fact]
	public void OptionsCommand_StabWeapon_RejectsPlayerWithoutBackstab()
	{
		var game = CreateGame();
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["rogue"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		player.Inventory.Add(new ItemInstance(CreateWeapon(ItemFlags.Stab)), 1);

		new OptionsCommand().Execute(CreateContext(player, "stabweapon dagger", "options"));

		Assert.Equal(string.Empty, player.StabWeapon);
	}
}
