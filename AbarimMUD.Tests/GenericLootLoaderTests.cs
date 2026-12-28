using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class GenericLootLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-generic-loot-tests-" + Guid.NewGuid().ToString("N"));

	public GenericLootLoaderTests()
	{
		Directory.CreateDirectory(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteGenericLoot(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "genericLoot.json"), json);

	[Fact]
	public void Load_ReadsGenericLootEntries()
	{
		WriteGenericLoot("""
			[
			  {
			    "item": "tinyEnchantmentStone",
			    "percentage": 10,
			    "minimumLevel": 5,
			    "maximumLevel": 19
			  }
			]
			""");

		var entry = Assert.Single(new GenericLootLoader(_dataDirectory).Load());

		Assert.Equal("tinyEnchantmentStone", entry.Item.Id);
		Assert.Equal(10, entry.Percentage);
		Assert.Equal(5, entry.MinimumLevel);
		Assert.Equal(19, entry.MaximumLevel);
	}

	[Fact]
	public void Load_DefaultsToAllLevelsAndFullChance()
	{
		WriteGenericLoot("""
			[
			  { "item": "tinyEnchantmentStone" }
			]
			""");

		var entry = Assert.Single(new GenericLootLoader(_dataDirectory).Load());

		Assert.Equal(100, entry.Percentage);
		Assert.Equal(1, entry.MinimumLevel);
		Assert.Equal(int.MaxValue, entry.MaximumLevel);
		Assert.True(entry.AppliesToLevel(1));
		Assert.True(entry.AppliesToLevel(100));
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFileMissing()
	{
		Assert.Empty(new GenericLootLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsInvalidEntry()
	{
		WriteGenericLoot("""
			[
			  { "item": "tinyEnchantmentStone", "percentage": 101 }
			]
			""");

		Assert.Throws<GameDataException>(() => new GenericLootLoader(_dataDirectory).Load());
	}
}
