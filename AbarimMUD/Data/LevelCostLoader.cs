using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>Loads level experience costs from <c>Data/levelCosts.json</c>.</summary>
public sealed class LevelCostLoader
{
	private const string LevelCostsFileName = "levelCosts.json";

	public LevelCostLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<LevelCost> Load()
	{
		var path = Path.Combine(DataDirectory, LevelCostsFileName);
		if (!File.Exists(path))
			throw new GameDataException($"Data file '{path}' does not exist.");

		var levelCosts = GameDataSerializer.DeserializeLevelCosts(File.ReadAllText(path));
		var levels = new HashSet<int>();

		foreach (var levelCost in levelCosts)
		{
			if (levelCost is null)
				throw new GameDataException("Level costs contain a null entry.");

			levelCost.Validate();

			if (!levels.Add(levelCost.Level))
				throw new GameDataException(
					$"Level cost for level {levelCost.Level} is defined more than once.");
		}

		return levelCosts;
	}
}
