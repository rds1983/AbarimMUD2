using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads shop definitions from <c>Data/shops/</c>, one shop per JSON file named after its id
/// (for example <c>smithy.json</c>).
/// </summary>
public sealed class ShopLoader
{
	private const string ShopsFolderName = "shops";

	public ShopLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Shop> Load()
	{
		var directory = Path.Combine(DataDirectory, ShopsFolderName);
		if (!Directory.Exists(directory))
			return Array.Empty<Shop>();

		var shops = new List<Shop>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
		{
			var shop = GameDataSerializer.DeserializeShop(File.ReadAllText(file));
			shop.Validate();

			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, shop.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Shop file '{fileName}.json' defines shop '{shop.Id}'; the file must be named after the id.");

			if (!ids.Add(shop.Id))
				throw new GameDataException($"Shop id '{shop.Id}' is defined more than once.");

			shops.Add(shop);
		}

		return shops;
	}
}
