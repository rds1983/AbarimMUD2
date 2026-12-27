using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>Loads room movement costs from <c>Data/moveCosts.json</c>.</summary>
public sealed class MoveCostLoader
{
	private const string MoveCostsFileName = "moveCosts.json";

	public MoveCostLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<MoveCost> Load()
	{
		var path = Path.Combine(DataDirectory, MoveCostsFileName);
		if (!File.Exists(path))
			throw new GameDataException($"Data file '{path}' does not exist.");

		var moveCosts = GameDataSerializer.DeserializeMoveCosts(File.ReadAllText(path));
		var types = new HashSet<RoomType>();

		foreach (var moveCost in moveCosts)
		{
			if (moveCost is null)
				throw new GameDataException("Move costs contain a null entry.");

			moveCost.Validate();

			if (!types.Add(moveCost.Type))
				throw new GameDataException(
					$"Move cost for room type '{moveCost.Type}' is defined more than once.");
		}

		return moveCosts;
	}
}
