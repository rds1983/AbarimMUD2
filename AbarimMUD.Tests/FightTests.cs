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
		Experience = 500,
		Gold = 50,
		Hitpoints = 50,
		ArmorClass = 1,
		Attacks = { new Attack { AttackType = AttackType.Bite, AttackBonus = 100, MinimumDamage = 1, MaximumDamage = 2 } },
	};

	private static Player CreatePlayer(string name = "Aragorn") => new()
	{
		Name = name,
		Account = new Account { Name = "acct" },
		Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 100,
			StartingMana = 0,
			StartingMoves = 0,
		},
	};

	private static (Game Game, Player Player, Room Room) CreateWorld(params LevelCost[] levelCosts)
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
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new[] { CreateWolf() },
			levelCosts: levelCosts,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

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
		Assert.Contains(player, fight.AttackerSide);
		Assert.Contains(wolf, fight.DefenderSide);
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
		fight.RunOpeningRound(player, wolf, events.Add);

		Assert.True(fight.IsOver);
		Assert.False(wolf.IsAlive);
		// The dead mobile is removed from the world and buried.
		Assert.Empty(game.MobileInstances);
		Assert.Equal(500, player.Experience);
		Assert.Equal(50, player.Gold);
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
		fight.RunOpeningRound(frail, wolf, events.Add);

		Assert.True(fight.IsOver);
		Assert.False(frail.IsAlive);
		// A dead player stays in the world; only the death is reported, with no burial.
		Assert.Contains(frail, game.PlayerInstances);
		Assert.Contains(events, e => e.Kind == FightEventKind.Death && e.Defender == frail);
		Assert.DoesNotContain(events, e => e.Kind == FightEventKind.Bury);
		// The dead player leaves the fight, so they can move again and recover.
		Assert.False(frail.IsFighting);
		Assert.Null(frail.ActiveFight);
	}

	[Fact]
	public void DeathHandler_RemovesTheMobileAndReportsItsBurial()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		wolf.TakeDamage(wolf.CurrentHitpoints);

		var events = new List<FightEvent>();
		DeathHandler.Process(wolf, player, events.Add);

		Assert.Empty(game.MobileInstances);
		Assert.Contains(events, e => e.Kind == FightEventKind.Death && ReferenceEquals(e.Defender, wolf));
		Assert.Contains(events, e => e.Kind == FightEventKind.Bury && ReferenceEquals(e.Defender, wolf));
	}

	[Fact]
	public void DeathHandler_AwardsExperienceToTheKiller()
	{
		var (game, player, room) = CreateWorld();
		var wolf = Wolf(game);
		var ally = CreatePlayer("Boromir");
		game.AddPlayerInstance(ally, room);
		wolf.TakeDamage(wolf.CurrentHitpoints);

		var events = new List<FightEvent>();
		DeathHandler.Process(wolf, player, events.Add);

		Assert.Equal(500, player.Experience);
		Assert.Equal(50, player.Gold);
		Assert.Equal(0, ally.Experience);
		Assert.Equal(0, ally.Gold);
		Assert.Contains(events, e =>
			e.Kind == FightEventKind.Experience
			&& ReferenceEquals(e.Attacker, player)
			&& ReferenceEquals(e.Defender, wolf)
			&& e.Experience == 500);
		Assert.Contains(events, e =>
			e.Kind == FightEventKind.Gold
			&& ReferenceEquals(e.Attacker, player)
			&& ReferenceEquals(e.Defender, wolf)
			&& e.Gold == 50);
	}

	[Fact]
	public void DeathHandler_AwardsAutoCalculatedExperienceWhenNull()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var definition = (Mobile)wolf.Definition;
		definition.Experience = null;
		var expected = definition.CalculateXpAward();
		wolf.TakeDamage(wolf.CurrentHitpoints);

		var events = new List<FightEvent>();
		DeathHandler.Process(wolf, player, events.Add);

		Assert.True(expected > 0);
		Assert.Equal(expected, player.Experience);
		Assert.Contains(events, e =>
			e.Kind == FightEventKind.Experience
			&& ReferenceEquals(e.Attacker, player)
			&& ReferenceEquals(e.Defender, wolf)
			&& e.Experience == expected);
	}

	[Fact]
	public void ExperienceEvent_RendersOnlyForTheKiller()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var experienceEvent = new FightEvent(
			FightEventKind.Experience, player, wolf, default, 0, 500);

		Assert.NotEmpty(FightRenderer.Render(experienceEvent, player, supportsColor: false));
		Assert.Empty(FightRenderer.Render(experienceEvent, wolf, supportsColor: false));
	}

	[Fact]
	public void GoldEvent_RendersForTheKillerAndOnlookers()
	{
		var (game, player, _) = CreateWorld();
		var wolf = Wolf(game);
		var onlooker = CreatePlayer("Onlooker");
		var goldEvent = new FightEvent(
			FightEventKind.Gold, player, wolf, default, 0, 0, null, 50);

		Assert.NotEmpty(FightRenderer.Render(goldEvent, player, supportsColor: false));
		Assert.NotEmpty(FightRenderer.Render(goldEvent, onlooker, supportsColor: false));
	}

	[Fact]
	public void DeathHandler_EmitsLevelUpEventWithAttributeGains()
	{
		var (game, player, _) = CreateWorld(new LevelCost { Level = 2, Experience = 500 });
		player.Class = new PlayerClass
		{
			Id = "warrior",
			StartingHitpoints = 200,
			StartingMana = 100,
			StartingMoves = 150,
			HitpointsPerLevel = 12,
			ManaPerLevel = 5,
			MovesPerLevel = 8,
		};
		player.RestoreAll();
		var wolf = Wolf(game);
		wolf.TakeDamage(wolf.CurrentHitpoints);

		var events = new List<FightEvent>();
		DeathHandler.Process(wolf, player, events.Add);

		Assert.Equal(2, player.Level);
		Assert.Equal(0, player.Experience);
		Assert.Equal(1, player.SkillPoints);
		var levelUp = Assert.Single(events, e => e.Kind == FightEventKind.LevelUp);
		Assert.NotNull(levelUp.LevelUp);
		Assert.Equal(new LevelUpGain(2, 12, 5, 8, 1), levelUp.LevelUp.Value);
		Assert.NotEmpty(FightRenderer.Render(levelUp, player, supportsColor: false));
		Assert.Empty(FightRenderer.Render(levelUp, wolf, supportsColor: false));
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

	[Fact]
	public void AttackingTheTargetJoinsTheAttackersSide()
	{
		var (game, player, room) = CreateWorld();
		var wolf = Wolf(game);
		var fight = game.StartFight(player, wolf);
		var ally = CreatePlayer("Boromir");
		game.AddPlayerInstance(ally, room);

		var joined = game.StartFight(ally, wolf);

		Assert.Same(fight, joined);
		Assert.Contains(ally, fight.AttackerSide);
		Assert.Equal(2, fight.AttackerSide.Count);
		Assert.True(ally.IsFighting);
	}

	[Fact]
	public void AttackingAFighterJoinsTheOpposingSide()
	{
		var (game, player, room) = CreateWorld();
		var wolf = Wolf(game);
		var fight = game.StartFight(player, wolf);
		var enemy = CreatePlayer("Boromir");
		game.AddPlayerInstance(enemy, room);

		var joined = game.StartFight(enemy, player);

		Assert.Same(fight, joined);
		Assert.Contains(enemy, fight.DefenderSide);
		Assert.Equal(2, fight.DefenderSide.Count);
		Assert.True(enemy.IsFighting);
	}

	[Fact]
	public void RunRound_RunsOpeningThenAllTargetAttacksThenRemaining()
	{
		var room = new Room { Id = 1, Name = "Room", Description = "A room." };
		var attacker = new MobileInstance(
			new Mobile
			{
				Id = "attacker",
				ShortName = "attacker",
				Description = ".",
				Keywords = { "attacker" },
				Level = 1,
				Hitpoints = 1000,
				Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1, Count = 2 } },
			},
			room);
		var defender = new MobileInstance(
			new Mobile
			{
				Id = "defender",
				ShortName = "defender",
				Description = ".",
				Keywords = { "defender" },
				Level = 1,
				Hitpoints = 1000,
				Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1, Count = 1 } },
			},
			room);

		var events = new List<FightEvent>();
		new Fight(attacker, defender).RunRound(events.Add);

		// One opening attack, then the defender's attack, then the attacker's remaining attack.
		Assert.Equal(
			new[] { attacker, defender, attacker },
			events.Select(e => e.Attacker).ToArray());
	}
}
