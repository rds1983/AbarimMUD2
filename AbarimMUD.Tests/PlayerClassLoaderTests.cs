using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Serialization;

namespace AbarimMUD.Tests;

public sealed class PlayerClassLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-class-tests-" + Guid.NewGuid().ToString("N"));

	public PlayerClassLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "PlayerClasses"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteClass(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "PlayerClasses", fileName), json);

	private const string WarriorJson = """
		{
		  "id": "warrior",
		  "name": "Warrior",
		  "description": "A disciplined fighter.",
		  "startingHitpoints": 30,
		  "startingMana": 0,
		  "startingMoves": 90,
		  "hitpointsPerLevel": 12,
		  "manaPerLevel": 0,
		  "movesPerLevel": 8
		}
		""";

	[Fact]
	public void Load_ReadsOneClassPerFile()
	{
		WriteClass("warrior.json", WarriorJson);
		WriteClass("mage.json", """
			{
			  "id": "mage",
			  "name": "Mage",
			  "description": "A scholar of the arcane.",
			  "startingHitpoints": 16,
			  "startingMana": 70,
			  "startingMoves": 75,
			  "hitpointsPerLevel": 6,
			  "manaPerLevel": 18,
			  "movesPerLevel": 6
			}
			""");

		var classes = new PlayerClassLoader(_dataDirectory).Load();

		Assert.Equal(2, classes.Count);
		var warrior = Assert.Single(classes, c => c.Id == "warrior");
		Assert.Equal("Warrior", warrior.Name);
		Assert.Equal(30, warrior.StartingHitpoints);
		Assert.Equal(12, warrior.HitpointsPerLevel);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFolderMissing()
	{
		var empty = Path.Combine(Path.GetTempPath(), "abarim-class-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new PlayerClassLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsDuplicateIds()
	{
		WriteClass("a.json", WarriorJson);
		WriteClass("b.json", WarriorJson);

		Assert.Throws<GameDataException>(() => new PlayerClassLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsInvalidClass()
	{
		WriteClass("broken.json", """
			{
			  "id": "broken",
			  "name": "Broken",
			  "description": "No starting hitpoints.",
			  "startingHitpoints": 0,
			  "startingMana": 0,
			  "startingMoves": 0,
			  "hitpointsPerLevel": 0,
			  "manaPerLevel": 0,
			  "movesPerLevel": 0
			}
			""");

		Assert.Throws<GameDataException>(() => new PlayerClassLoader(_dataDirectory).Load());
	}
}
