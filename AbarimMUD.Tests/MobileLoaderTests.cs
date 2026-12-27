using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class MobileLoaderTests : IDisposable
{
	private const string CombatFields = """
		"level": 3, "hitpoints": 25, "armorClass": 9, "damageReduction": 0,
		"attacks": [ { "attackType": "bite", "attackBonus": 2, "penetration": 5, "minimumDamage": 2, "maximumDamage": 5 } ]
		""";

	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-mobile-tests-" + Guid.NewGuid().ToString("N"));

	public MobileLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "mobiles"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteMobile(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "mobiles", fileName), json);

	[Fact]
	public void Load_ReadsOneMobilePerFile()
	{
		WriteMobile("wolf.json", $$"""
			{
			  "id": "grayWolf",
			  "shortName": "a gray wolf",
			  "longName": "a gray wolf growls at you.",
			  "description": "A lean gray wolf.",
			  "keywords": [ "wolf", "gray" ],
			  {{CombatFields}}
			}
			""");
		WriteMobile("guard.json", $$"""
			{
			  "id": "cityGuard",
			  "shortName": "a city guard",
			  "description": "A stern guard.",
			  "keywords": [ "guard" ],
			  {{CombatFields}}
			}
			""");

		var mobiles = new MobileLoader(_dataDirectory).Load();

		Assert.Equal(2, mobiles.Count);
		var wolf = Assert.Single(mobiles, m => m.Id == "grayWolf");
		Assert.Equal("a gray wolf", wolf.ShortName);
		Assert.Null(wolf.Keywords.FirstOrDefault(k => k == "missing"));
	}

	[Fact]
	public void Load_ReadsExperienceRewardWithCommas()
	{
		WriteMobile("wolf.json", $$"""
			{
			  "id": "grayWolf",
			  "shortName": "a gray wolf",
			  "description": "A lean gray wolf.",
			  "keywords": [ "wolf" ],
			  "experience": "1,234",
			  {{CombatFields}}
			}
			""");

		var wolf = Assert.Single(new MobileLoader(_dataDirectory).Load());

		Assert.Equal(1234L, wolf.Experience);
	}

	[Fact]
	public void Load_ReadsGoldRewardWithCommas()
	{
		WriteMobile("wolf.json", $$"""
			{
			  "id": "grayWolf",
			  "shortName": "a gray wolf",
			  "description": "A lean gray wolf.",
			  "keywords": [ "wolf" ],
			  "gold": "1,234",
			  {{CombatFields}}
			}
			""");

		var wolf = Assert.Single(new MobileLoader(_dataDirectory).Load());

		Assert.Equal(1234L, wolf.Gold);
	}

	[Fact]
	public void Load_ReadsCombatAttributesAndGroupsAttacks()
	{
		WriteMobile("wolf.json", """
			{
			  "id": "grayWolf",
			  "shortName": "a gray wolf",
			  "description": "A lean gray wolf.",
			  "keywords": [ "wolf" ],
			  "level": 3,
			  "hitpoints": 25,
			  "armorClass": 9,
			  "damageReduction": 10,
			  "attacks": [
			    { "attackType": "bite", "attackBonus": 2, "penetration": 5, "minimumDamage": 2, "maximumDamage": 5 },
			    { "attackType": "bite", "attackBonus": 2, "penetration": 5, "minimumDamage": 2, "maximumDamage": 5 },
			    { "attackType": "claw", "attackBonus": 2, "penetration": 5, "minimumDamage": 1, "maximumDamage": 3 }
			  ]
			}
			""");

		var wolf = Assert.Single(new MobileLoader(_dataDirectory).Load());

		Assert.Equal(3, wolf.Level);
		Assert.Equal(25, wolf.Hitpoints);
		Assert.Equal(9, wolf.ArmorClass);
		Assert.Equal(10, wolf.DamageReduction);
		Assert.Equal(2, wolf.Attacks.Count);
		Assert.Equal(2, wolf.Attacks.Single(a => a.AttackType == AttackType.Bite).Count);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenNoMobilesFolder()
	{
		Directory.Delete(Path.Combine(_dataDirectory, "mobiles"));

		var mobiles = new MobileLoader(_dataDirectory).Load();

		Assert.Empty(mobiles);
	}

	[Fact]
	public void Load_ThrowsOnDuplicateIds()
	{
		WriteMobile("a.json", $$"""
			{ "id": "wolf", "shortName": "a wolf", "description": "d", "keywords": [ "wolf" ], {{CombatFields}} }
			""");
		WriteMobile("b.json", $$"""
			{ "id": "WOLF", "shortName": "another wolf", "description": "d", "keywords": [ "wolf" ], {{CombatFields}} }
			""");

		Assert.Throws<GameDataException>(() => new MobileLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Game_ExposesMobilesById()
	{
		WriteMobile("wolf.json", $$"""
			{ "id": "grayWolf", "shortName": "a gray wolf", "description": "d", "keywords": [ "wolf" ], {{CombatFields}} }
			""");

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				IdRange = new IdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Start", Description = "Desc." } },
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoom = new Room { Id = 1  }},
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new MobileLoader(_dataDirectory).Load(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		Assert.Single(game.Mobiles);
		Assert.True(game.TryGetMobile("graywolf", out var mobile));
		Assert.Equal("a gray wolf", mobile!.ShortName);
	}
}