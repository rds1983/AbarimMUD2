using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class MobileLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-mobile-tests-" + Guid.NewGuid().ToString("N"));

	public MobileLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "Mobiles"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteMobile(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "Mobiles", fileName), json);

	[Fact]
	public void Load_ReadsOneMobilePerFile()
	{
		WriteMobile("wolf.json", """
			{
			  "id": "grayWolf",
			  "shortName": "a gray wolf",
			  "longName": "a gray wolf growls at you.",
			  "description": "A lean gray wolf.",
			  "keywords": [ "wolf", "gray" ]
			}
			""");
		WriteMobile("guard.json", """
			{
			  "id": "cityGuard",
			  "shortName": "a city guard",
			  "description": "A stern guard.",
			  "keywords": [ "guard" ]
			}
			""");

		var mobiles = new MobileLoader(_dataDirectory).Load();

		Assert.Equal(2, mobiles.Count);
		var wolf = Assert.Single(mobiles, m => m.Id == "grayWolf");
		Assert.Equal("a gray wolf", wolf.ShortName);
		Assert.Null(wolf.Keywords.FirstOrDefault(k => k == "missing"));
	}

	[Fact]
	public void Load_ReturnsEmptyWhenNoMobilesFolder()
	{
		Directory.Delete(Path.Combine(_dataDirectory, "Mobiles"));

		var mobiles = new MobileLoader(_dataDirectory).Load();

		Assert.Empty(mobiles);
	}

	[Fact]
	public void Load_ThrowsOnDuplicateIds()
	{
		WriteMobile("a.json", """
			{ "id": "wolf", "shortName": "a wolf", "description": "d", "keywords": [ "wolf" ] }
			""");
		WriteMobile("b.json", """
			{ "id": "WOLF", "shortName": "another wolf", "description": "d", "keywords": [ "wolf" ] }
			""");

		Assert.Throws<GameDataException>(() => new MobileLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Game_ExposesMobilesById()
	{
		WriteMobile("wolf.json", """
			{ "id": "grayWolf", "shortName": "a gray wolf", "description": "d", "keywords": [ "wolf" ] }
			""");

		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms = { new Room { Id = 1, Name = "Start", Description = "Desc." } },
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			new MobileLoader(_dataDirectory).Load());

		Assert.Single(game.Mobiles);
		Assert.True(game.TryGetMobile("graywolf", out var mobile));
		Assert.Equal("a gray wolf", mobile!.ShortName);
	}
}
