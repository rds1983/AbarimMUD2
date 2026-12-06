using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Serialization;

/// <summary>
/// Loads player class definitions from <c>Data/PlayerClasses/</c>, one class per JSON file.
/// </summary>
public sealed class PlayerClassLoader
{
	private const string PlayerClassesFolderName = "PlayerClasses";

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

			if (!ids.Add(playerClass.Id))
				throw new GameDataException(
					$"Player class id '{playerClass.Id}' is defined more than once.");

			classes.Add(playerClass);
		}

		return classes;
	}
}
