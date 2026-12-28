using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>Loads the generic loot table from <c>Data/genericLoot.json</c>.</summary>
public sealed class GenericLootLoader
{
	private const string GenericLootFileName = "genericLoot.json";

	public GenericLootLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<GenericLootEntry> Load()
	{
		var path = Path.Combine(DataDirectory, GenericLootFileName);
		if (!File.Exists(path))
			return Array.Empty<GenericLootEntry>();

		var entries = GameDataSerializer.DeserializeGenericLoot(File.ReadAllText(path));
		foreach (var entry in entries)
		{
			if (entry is null)
				throw new GameDataException("Generic loot contains a null entry.");

			entry.Validate();
		}

		return entries;
	}
}
