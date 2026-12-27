using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads player class definitions from <c>Data/playerClasses/</c>, one class per JSON file
/// named after its id (for example <c>warrior.json</c>).
/// </summary>
public sealed class PlayerClassLoader
{
	private const string PlayerClassesFolderName = "playerClasses";

	public PlayerClassLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<PlayerClass> Load()
	{
		var classesDirectory = Path.Combine(DataDirectory, PlayerClassesFolderName);
		if (!Directory.Exists(classesDirectory))
			return Array.Empty<PlayerClass>();

		var classes = new List<PlayerClass>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(classesDirectory, "*.json"))
		{
			var playerClass = GameDataSerializer.DeserializePlayerClass(File.ReadAllText(file));
			playerClass.Validate();

			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, playerClass.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Player class file '{fileName}.json' defines class '{playerClass.Id}'; the file must be named after the id.");

			if (!ids.Add(playerClass.Id))
				throw new GameDataException(
					$"Player class id '{playerClass.Id}' is defined more than once.");

			classes.Add(playerClass);
		}

		return classes;
	}
}
