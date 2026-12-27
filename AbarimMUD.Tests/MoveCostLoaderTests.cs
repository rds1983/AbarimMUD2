using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class MoveCostLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-move-cost-tests-" + Guid.NewGuid().ToString("N"));

	public MoveCostLoaderTests()
	{
		Directory.CreateDirectory(_dataDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteMoveCosts(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "moveCosts.json"), json);

	[Fact]
	public void Load_ReadsRoomTypesAndMoves()
	{
		WriteMoveCosts("""
			[
			  { "type": "street", "moves": 1 },
			  { "type": "woodland", "moves": 3 }
			]
			""");

		var costs = new MoveCostLoader(_dataDirectory).Load();

		Assert.Equal(2, costs.Count);
		Assert.Equal(RoomType.Street, costs[0].Type);
		Assert.Equal(1, costs[0].Moves);
		Assert.Equal(RoomType.Woodland, costs[1].Type);
		Assert.Equal(3, costs[1].Moves);
	}

	[Fact]
	public void Load_ThrowsWhenFileMissing()
	{
		Assert.Throws<GameDataException>(() => new MoveCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicateType()
	{
		WriteMoveCosts("""
			[
			  { "type": "street", "moves": 1 },
			  { "type": "street", "moves": 2 }
			]
			""");

		Assert.Throws<GameDataException>(() => new MoveCostLoader(_dataDirectory).Load());
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void Load_ThrowsOnNonPositiveMoves(int moves)
	{
		WriteMoveCosts($$"""
			[
			  { "type": "street", "moves": {{moves}} }
			]
			""");

		Assert.Throws<GameDataException>(() => new MoveCostLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnUnknownType()
	{
		WriteMoveCosts("""
			[
			  { "type": "lava", "moves": 1 }
			]
			""");

		Assert.Throws<GameDataException>(() => new MoveCostLoader(_dataDirectory).Load());
	}
}
