using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class UseCommandTests
{
	private static Ability CreateAbility(string id, ModifierType modifier)
	{
		var ability = new Ability
		{
			Id = id,
			Name = id,
			Description = "A replenishing potion.",
			Type = AbilityType.Spell,
			Affects = new AbilityAffects { DurationInSeconds = 60 },
		};
		ability.Affects.Values[modifier] = new Affect(modifier, null);
		return ability;
	}

	private static Item CreatePotion(
		string id,
		string shortName,
		string keyword,
		string abilityId) => new()
	{
		Id = id,
		ShortName = shortName,
		Description = "A potion.",
		Keywords = { "potion", keyword },
		Type = ItemType.Potion,
		Ability = new AbilityPower
		{
			Ability = new Ability { Id = abilityId },
			Power = 60,
		},
	};

	private static (Game Game, Player Player) CreateGame(
		IEnumerable<Item> items,
		IEnumerable<Ability> abilities)
	{
		var room = new Room { Id = 1, Name = "Hall", Description = "A hall." };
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
			items: items,
			abilities: abilities,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass
			{
				Id = "warrior",
				StartingHitpoints = 100,
				StartingMana = 100,
				StartingMoves = 100,
			},
		};
		game.AddPlayerInstance(player, room);
		return (game, player);
	}

	private static (CommandContext Context, List<string> Output) CreateContext(
		Player player,
		string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			player,
			"use",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		return (context, output);
	}

	[Theory]
	[InlineData(ModifierType.HitpointsRegenAbsolute2)]
	[InlineData(ModifierType.ManaRegenAbsolute2)]
	[InlineData(ModifierType.MovesRegenAbsolute2)]
	public void UseCommand_ConsumesPotionAndAppliesItsAffect(ModifierType modifier)
	{
		const string abilityId = "potionOfHealing";
		const string itemId = "novicePotionOfHealing";
		var ability = CreateAbility(abilityId, modifier);
		var potion = CreatePotion(itemId, "a novice potion of healing", "healing", abilityId);
		var (game, player) = CreateGame(new[] { potion }, new[] { ability });
		var item = game.Items[itemId];
		player.Inventory.Add(new ItemInstance(item), 2);
		var (context, output) = CreateContext(player, "healing");

		new UseCommand().Execute(context);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(item)));
		var temporaryAffect = Assert.Single(player.TemporaryAffects).Value;
		Assert.Same(ability, temporaryAffect.AbilityPower.Ability);
		Assert.Equal(60, temporaryAffect.AbilityPower.Power);
		var stats = player.CreatureStats;
		Assert.Equal(60, modifier switch
		{
			ModifierType.HitpointsRegenAbsolute2 => stats.HitpointsRegenAbsolute2,
			ModifierType.ManaRegenAbsolute2 => stats.ManaRegenAbsolute2,
			ModifierType.MovesRegenAbsolute2 => stats.MovesRegenAbsolute2,
			_ => throw new ArgumentOutOfRangeException(nameof(modifier)),
		});
		Assert.NotEmpty(output);
	}

	[Fact]
	public void UseCommand_RejectsAmbiguousItems()
	{
		var healingAbility = CreateAbility("potionOfHealing", ModifierType.HitpointsRegenAbsolute2);
		var manaAbility = CreateAbility("potionOfMana", ModifierType.ManaRegenAbsolute2);
		var healing = CreatePotion(
			"novicePotionOfHealing", "a novice potion of healing", "healing", "potionOfHealing");
		var mana = CreatePotion(
			"novicePotionOfMana", "a novice potion of mana", "mana", "potionOfMana");
		var (game, player) = CreateGame(new[] { healing, mana }, new[] { healingAbility, manaAbility });
		var healingItem = game.Items[healing.Id];
		var manaItem = game.Items[mana.Id];
		player.Inventory.Add(new ItemInstance(healingItem), 1);
		player.Inventory.Add(new ItemInstance(manaItem), 1);
		var (context, output) = CreateContext(player, "potion");

		new UseCommand().Execute(context);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(healingItem)));
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(manaItem)));
		Assert.Empty(player.TemporaryAffects);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void UseCommand_RejectsNonPotion()
	{
		var scroll = new Item
		{
			Id = "testScroll",
			ShortName = "a test scroll",
			Description = "A scroll.",
			Keywords = { "scroll" },
			Type = ItemType.Scroll,
		};
		var (game, player) = CreateGame(new[] { scroll }, Array.Empty<Ability>());
		var item = game.Items[scroll.Id];
		player.Inventory.Add(new ItemInstance(item), 1);
		var (context, output) = CreateContext(player, "scroll");

		new UseCommand().Execute(context);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(item)));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void UseCommand_RejectsMissingItem()
	{
		var (_, player) = CreateGame(Array.Empty<Item>(), Array.Empty<Ability>());
		var (context, output) = CreateContext(player, "healing");

		new UseCommand().Execute(context);

		Assert.NotEmpty(output);
	}
}
