using AbarimMUD.Data;

namespace AbarimMUD.Tests;

public sealed class SkillCostLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-skill-cost-tests-" + Guid.NewGuid().ToString("N"));

	public SkillCostLoaderTests()
	{
		Directory.CreateDirectory(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteSkillCosts(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "skillCosts.json"), json);

	[Fact]
	public void Load_ReadsCommaFormattedGold()
	{
		WriteSkillCosts("""
			[
			  { "pointsSpent": 0, "gold": "10" },
			  { "pointsSpent": 100, "gold": "102,010" }
			]
			""");

		var costs = new SkillCostLoader(_dataDirectory).Load();

		Assert.Equal(2, costs.Count);
		Assert.Equal(0, costs[0].PointsSpent);
		Assert.Equal(10L, costs[0].Gold);
		Assert.Equal(100, costs[1].PointsSpent);
		Assert.Equal(102010L, costs[1].Gold);
	}

	[Fact]
	public void Load_ThrowsWhenFileMissing()
	{
		Assert.Throws<GameDataException>(() => new SkillCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicatePointsSpent()
	{
		WriteSkillCosts("""
			[
			  { "pointsSpent": 0, "gold": "10" },
			  { "pointsSpent": 0, "gold": "20" }
			]
			""");

		Assert.Throws<GameDataException>(() => new SkillCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnInvalidCost()
	{
		WriteSkillCosts("""
			[
			  { "pointsSpent": 0, "gold": "-1" }
			]
			""");

		Assert.Throws<GameDataException>(() => new SkillCostLoader(_dataDirectory).Load());
	}
}
