using AbarimMUD.Data;

namespace AbarimMUD.Tests;

public sealed class LevelCostLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-level-cost-tests-" + Guid.NewGuid().ToString("N"));

	public LevelCostLoaderTests()
	{
		Directory.CreateDirectory(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteLevelCosts(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "levelCosts.json"), json);

	[Fact]
	public void Load_ReadsCommaFormattedExperience()
	{
		WriteLevelCosts("""
			[
			  { "level": 2, "experience": "2,000" },
			  { "level": 100, "experience": "1,000,000,000" }
			]
			""");

		var costs = new LevelCostLoader(_dataDirectory).Load();

		Assert.Equal(2, costs.Count);
		Assert.Equal(2, costs[0].Level);
		Assert.Equal(2000L, costs[0].Experience);
		Assert.Equal(100, costs[1].Level);
		Assert.Equal(1_000_000_000L, costs[1].Experience);
	}

	[Fact]
	public void Load_ThrowsWhenFileMissing()
	{
		Assert.Throws<GameDataException>(() => new LevelCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicateLevel()
	{
		WriteLevelCosts("""
			[
			  { "level": 2, "experience": "2,000" },
			  { "level": 2, "experience": "4,000" }
			]
			""");

		Assert.Throws<GameDataException>(() => new LevelCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnInvalidCost()
	{
		WriteLevelCosts("""
			[
			  { "level": 1, "experience": "0" }
			]
			""");

		Assert.Throws<GameDataException>(() => new LevelCostLoader(_dataDirectory).Load());
	}
}
