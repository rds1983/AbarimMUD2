using AbarimMUD.Activities;
using AbarimMUD.Console;
using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class AutoHealCommandTests
{
	private static Ability CreateHealAbility(string id = "cureLightWounds") => new()
	{
		Id = id,
		Name = "Cure Light Wounds",
		Description = "Heals wounds.",
		Type = AbilityType.Spell,
		ManaCost = 10,
		HitToUser = "You feel better.",
		HitToRoom = "{user.Name} feels better.",
		InstantEffects =
		{
			new InstantEffect { Type = InstantEffectType.Heal, Power = new ValueRange(20, 20) },
		},
	};

	private static Ability CreateNonHealingSpell() => new()
	{
		Id = "accuracy",
		Name = "Accuracy",
		Description = "Improves accuracy.",
		Type = AbilityType.Spell,
	};

	private static (Game Game, Player Player, Room Room) CreateWorld(Ability ability)
	{
		var room = new Room { Id = 1, Name = "Hall", Description = "A hall." };
		var cleric = new PlayerClass
		{
			Id = "cleric",
			Name = "Cleric",
			Description = "A cleric.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		};
		var restoration = new Skill
		{
			Id = "restoration",
			Name = "Restoration",
			Description = "Healing arts.",
			Class = new PlayerClass { Id = "cleric" },
		};
		var skillLevel = new SkillLevel();
		skillLevel.Abilities[new Ability { Id = ability.Id }] = 0;
		restoration.Levels.Add(skillLevel);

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
			playerClasses: new[] { cleric },
			skills: new[] { restoration },
			abilities: new[] { ability },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
		GameContext.Game = game;

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["cleric"],
		};
		game.AddPlayerInstance(player, room);
		player.Skills.Add(new PlayerSkill(game.Skills["restoration"], 1));
		return (game, player, room);
	}

	private static List<string> ExecuteAutoHeal(Player player, string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			player,
			"autoheal",
			argument,
			new TextConnection(new StringReader(string.Empty), new StringWriter()),
			output.Add);
		new AutoHealCommand().Execute(context);
		return output;
	}

	[Fact]
	public void AutoHealCommand_SetsPartialQuotedHealingSpell()
	{
		var ability = CreateHealAbility();
		var (game, player, _) = CreateWorld(ability);
		player.TakeDamage(50);

		ExecuteAutoHeal(player, "'cure l'");

		Assert.Same(game.Abilities["cureLightWounds"], player.AutoHealSpell);
	}

	[Fact]
	public void AutoHealCommand_RejectsWhenNearlyFullHealth()
	{
		var ability = CreateHealAbility();
		var (_, player, _) = CreateWorld(ability);
		player.TakeDamage(5);

		ExecuteAutoHeal(player, "'cure l'");

		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void AutoHealCommand_RejectsNonHealingSpell()
	{
		var ability = CreateNonHealingSpell();
		var (_, player, _) = CreateWorld(ability);

		ExecuteAutoHeal(player, "'accuracy'");

		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void AutoHealCommand_RejectsWhenManaIsInsufficientForFirstCast()
	{
		var ability = CreateHealAbility();
		ability.ManaCost = 200;
		var (_, player, _) = CreateWorld(ability);

		ExecuteAutoHeal(player, "'cureLightWounds'");

		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void PlayerUtilityActivity_CastsAutoHealUntilWithinTenPercentOfMax()
	{
		var ability = CreateHealAbility();
		var (game, player, _) = CreateWorld(ability);
		player.TakeDamage(50);
		player.AutoHealSpell = game.Abilities["cureLightWounds"];

		new PlayerUtilityActivity().Run();
		Assert.Equal(70, player.CurrentHitpoints);
		Assert.Equal(90, player.CurrentMana);
		Assert.Same(game.Abilities["cureLightWounds"], player.AutoHealSpell);

		new PlayerUtilityActivity().Run();
		Assert.Equal(90, player.CurrentHitpoints);
		Assert.Equal(80, player.CurrentMana);
		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void PlayerUtilityActivity_StopsAutoHealWhenManaRunsOut()
	{
		var ability = CreateHealAbility();
		ability.ManaCost = 95;
		var (game, player, _) = CreateWorld(ability);
		player.TakeDamage(50);
		player.AutoHealSpell = game.Abilities["cureLightWounds"];

		new PlayerUtilityActivity().Run();

		Assert.Equal(70, player.CurrentHitpoints);
		Assert.Equal(5, player.CurrentMana);
		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void PlayerUtilityActivity_StopsAutoHealWhenPlayerTakesDamage()
	{
		var ability = CreateHealAbility();
		var (game, player, _) = CreateWorld(ability);
		player.TakeDamage(50);
		player.AutoHealSpell = game.Abilities["cureLightWounds"];

		player.TakeDamage(10);

		Assert.Null(player.AutoHealSpell);
	}

	[Fact]
	public void InterruptAutoHeal_ClearsSpellAndNotifiesPlayer()
	{
		var ability = CreateHealAbility();
		var (game, player, _) = CreateWorld(ability);
		var output = new StringWriter();
		player.Session = new GameSession(
			new TextConnection(new StringReader(string.Empty), output));
		player.AutoHealSpell = game.Abilities["cureLightWounds"];

		player.InterruptAutoHeal("you were attacked");

		Assert.Null(player.AutoHealSpell);
		Assert.NotEmpty(output.ToString());
	}

	[Fact]
	public void CompleteAutoHeal_ClearsSpellAndNotifiesPlayer()
	{
		var ability = CreateHealAbility();
		var (game, player, _) = CreateWorld(ability);
		var output = new StringWriter();
		player.Session = new GameSession(
			new TextConnection(new StringReader(string.Empty), output));
		player.AutoHealSpell = game.Abilities["cureLightWounds"];

		player.CompleteAutoHeal();

		Assert.Null(player.AutoHealSpell);
		Assert.NotEmpty(output.ToString());
	}

	[Fact]
	public void GameHandler_ClearsAutoHealOnPlayerAction()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(),
			"abarim-autoheal-action-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);

		GameSession? session = null;
		try
		{
			GameContext.Store = new AbarimMUD.Data.GameStore(dataDirectory);
			var ability = CreateHealAbility();
			var (game, player, _) = CreateWorld(ability);
			var output = new StringWriter();
			session = new GameSession(
				new TextConnection(new StringReader(string.Empty), output));
			session.EnterGameplay(player, returnToMenu: false);
			player.TakeDamage(50);
			player.AutoHealSpell = game.Abilities["cureLightWounds"];

			session.Process("look");

			Assert.Null(player.AutoHealSpell);
		}
		finally
		{
			session?.Log?.Dispose();
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}
}
