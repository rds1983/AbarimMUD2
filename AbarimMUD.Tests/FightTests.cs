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
	public void MovingToAnotherRoom_EndsTheFight()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		game.StartFight(player, wolf);

		player.MoveTo(new Room { Id = 2, Name = "Forest", Description = "A forest." });

		Assert.Empty(game.Fights);
		Assert.False(player.IsFighting);
		Assert.False(wolf.IsFighting);
	}

	[Fact]
	public void RunRound_StopsWhenTargetDies_AndBuriesTheMobile()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);

		// Defeat the wolf up front so the finish path runs without relying on a dice roll.
		wolf.TakeDamage(wolf.CurrentHitpoints);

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

		var frail = CreatePlayer();
		game.AddPlayerInstance(frail, game.GetStartingRoom());

		// Defeat the player up front so the finish path runs deterministically.
		frail.TakeDamage(frail.CurrentHitpoints);

		var events = new List<FightEvent>();
		var fight = game.StartFight(frail, wolf);
		fight.RunOpeningRound(events.Add);

		Assert.True(fight.IsOver);
		Assert.False(frail.IsAlive);
		// A dead player stays in the world; only the death is reported, with no burial.
		Assert.Contains(frail, game.PlayerInstances);
		Assert.Contains(events, e => e.Kind == FightEventKind.Death && e.Defender == frail);
		Assert.DoesNotContain(events, e => e.Kind == FightEventKind.Bury);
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
