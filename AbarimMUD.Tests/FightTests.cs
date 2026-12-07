using AbarimMUD.Activities;
using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class FightTests
{
	private static void SetClock(Game game) => GameContext.Game = game;

	private static Mobile CreateWolf() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		Description = "A wolf.",
		Keywords = { "wolf" },
		Level = 3,
		Hitpoints = 50,
		ArmorClass = 1,
		Attacks = { new Attack { AttackType = AttackType.Bite, AttackBonus = 100, MinimumDamage = 1, MaximumDamage = 2 } },
	};

	private static Player CreatePlayer() => new()
	{
		Name = "Aragorn",
		Account = new Account { Name = "acct" },
		Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 100,
			StartingMana = 0,
			StartingMoves = 0,
		},
	};

	/// <summary>A player whose unarmed attacks always hit for a predictable amount.</summary>
	private static Player CreateDeadlyPlayer()
	{
		var player = CreatePlayer();
		var ring = new Item
		{
			Id = "trainingRing",
			ShortName = "a training ring",
			Description = "A ring.",
			Keywords = { "ring" },
			Type = ItemType.EquipmentFinger,
			WornAffects = { [ModifierType.MartialArtsAttackBonus] = 100, [ModifierType.MartialArtsDamage] = 20 },
		};
		player.Equipment.Equip(new ItemInstance(ring));
		return player;
	}

	private static (Game Game, Player Player, Room Room) CreateWorld()
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		room.AddMobileSpawn("grayWolf");

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					RoomIdRange = new RoomIdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() });

		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();
		SetClock(game);

		var player = CreatePlayer();
		game.AddPlayerInstance(player, room);
		return (game, player, room);
	}

	private static MobileInstance Wolf(Game game) => Assert.Single(game.MobileInstances);

	[Fact]
	public void StartFight_RegistersFightAndMarksCreatures()
	{
		var (game, player, room) = CreateWorld();
		var wolf = Wolf(game);

		var fight = game.StartFight(player, wolf);

		Assert.Single(game.Fights);
		Assert.True(player.IsFighting);
		Assert.True(wolf.IsFighting);
		Assert.Same(fight, player.ActiveFight);
	}

	[Fact]
	public void EndFight_ClearsActiveFight()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var fight = game.StartFight(player, wolf);

		Assert.True(game.EndFight(fight));

		Assert.Empty(game.Fights);
		Assert.False(player.IsFighting);
		Assert.False(wolf.IsFighting);
	}

	[Fact]
	public void RunRound_ResolvesAttacksInOrderAndHits()
	{
		var (game, _, _) = CreateWorld();
		var player = CreateDeadlyPlayer();
		game.AddPlayerInstance(player, game.GetStartingRoom());
		var wolf = Wolf(game);
		var events = new List<FightEvent>();

		var fight = game.StartFight(player, wolf);
		fight.RunRound(events.Add);

		// The player's punch and the wolf's bite both land (their bonuses are huge).
		Assert.Contains(events, e => e.Kind == FightEventKind.Hit && e.Attacker == player);
		Assert.Contains(events, e => e.Kind == FightEventKind.Hit && e.Attacker == wolf);
	}

	[Fact]
	public void RunRound_StopsWhenTargetDies_AndBuriesTheMobile()
	{
		var (game, _, _) = CreateWorld();
		var player = CreateDeadlyPlayer();
		game.AddPlayerInstance(player, game.GetStartingRoom());
		var wolf = Wolf(game);

		// Wound the wolf so a single opening attack kills it.
		wolf.TakeDamage(wolf.CurrentHitpoints - 1);

		var events = new List<FightEvent>();
		var fight = game.StartFight(player, wolf);
		fight.RunOpeningRound(events.Add);

		Assert.True(fight.IsOver);
		Assert.False(wolf.IsAlive);
		// The dead mobile is removed from the world and buried.
		Assert.Empty(game.MobileInstances);
		Assert.Contains(events, e => e.Kind == FightEventKind.Death);
		Assert.Contains(events, e => e.Kind == FightEventKind.Bury);
	}

	[Fact]
	public void PlayerDeath_JustEndsTheFight()
	{
		var (game, _, _) = CreateWorld();
		var wolf = Wolf(game);

		// A frail player (1 hit point) facing a wolf that always hits hard: the player's
		// opening attack may not kill the wolf, so the wolf's bite ends them.
		var frail = CreatePlayer();
		game.AddPlayerInstance(frail, game.GetStartingRoom());

		// Wound it after adding (AddPlayerInstance restores stats).
		frail.TakeDamage(frail.CurrentHitpoints - 1);

		var events = new List<FightEvent>();
		var fight = game.StartFight(frail, wolf);
		fight.RunOpeningRound(events.Add);
		for (var i = 0; i < 100 && !fight.IsOver; i++)
			fight.RunRound(events.Add);

		Assert.False(frail.IsAlive);
		// The player is still in the world (death does not remove them).
		Assert.Contains(frail, game.PlayerInstances);
		Assert.Contains(events, e => e.Kind == FightEventKind.Death && e.Defender == frail);
	}

	[Fact]
	public void FightActivity_AdvancesFightsAfterTheInterval()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var fight = game.StartFight(player, wolf);
		fight.LastRound = DateTime.UtcNow.AddSeconds(-10);   // due now

		new FightActivity().Run();

		Assert.True(fight.LastRound > DateTime.UtcNow.AddSeconds(-5));
	}

	[Fact]
	public void FightActivity_DoesNotAdvanceFightsBeforeTheInterval()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var fight = game.StartFight(player, wolf);
		var started = DateTime.UtcNow;
		fight.LastRound = started;

		new FightActivity().Run();

		Assert.Equal(started, fight.LastRound);
	}
}
