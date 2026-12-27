using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads item definitions from <c>Data/items/</c>, one item per JSON file named after its
/// id ignoring case (for example <c>novicePotionOfHealing.json</c>).
/// </summary>
public sealed class ItemLoader
{
	private const string ItemsFolderName = "items";

	public ItemLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Item> Load()
	{
		var itemsDirectory = Path.Combine(DataDirectory, ItemsFolderName);
		if (!Directory.Exists(itemsDirectory))
			return Array.Empty<Item>();

		var items = new List<Item>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(itemsDirectory, "*.json"))
		{
			var item = GameDataSerializer.DeserializeItem(File.ReadAllText(file));
			item.Validate();

			// The file name is the id, so a mismatch indicates a misnamed file.
			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, item.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Item file '{fileName}.json' defines item '{item.Id}'; the file must be named after the id.");

			if (!ids.Add(item.Id))
				throw new GameDataException(
					$"Item id '{item.Id}' is defined more than once.");

			items.Add(item);
		}

		return items;
	}
}
