using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads enchantment definitions from <c>Data/enchantments/</c>, one enchantment per JSON
/// file named after its id (for example <c>accuracy.json</c>).
/// </summary>
public sealed class EnchantmentLoader
{
	private const string EnchantmentsFolderName = "enchantments";

	public EnchantmentLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Enchantment> Load()
	{
		var enchantmentsDirectory = Path.Combine(DataDirectory, EnchantmentsFolderName);
		if (!Directory.Exists(enchantmentsDirectory))
			return Array.Empty<Enchantment>();

		var enchantments = new List<Enchantment>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(enchantmentsDirectory, "*.json"))
		{
			var enchantment = GameDataSerializer.DeserializeEnchantment(File.ReadAllText(file));
			enchantment.Validate();

			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, enchantment.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Enchantment file '{fileName}.json' defines enchantment '{enchantment.Id}'; the file must be named after the id.");

			if (!ids.Add(enchantment.Id))
				throw new GameDataException(
					$"Enchantment id '{enchantment.Id}' is defined more than once.");

			enchantments.Add(enchantment);
		}

		return enchantments;
	}
}
