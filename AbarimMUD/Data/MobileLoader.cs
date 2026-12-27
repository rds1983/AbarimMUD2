using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads mobile definitions from <c>Data/mobiles/</c>, one mobile per JSON file named after
/// its id (for example <c>grayWolf.json</c>).
/// </summary>
public sealed class MobileLoader
{
	private const string MobilesFolderName = "mobiles";

	public MobileLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Mobile> Load()
	{
		var mobilesDirectory = Path.Combine(DataDirectory, MobilesFolderName);
		if (!Directory.Exists(mobilesDirectory))
			return Array.Empty<Mobile>();

		var mobiles = new List<Mobile>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(mobilesDirectory, "*.json"))
		{
			var mobile = GameDataSerializer.DeserializeMobile(File.ReadAllText(file));
			mobile.GroupAttacks();
			mobile.Validate();

			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, mobile.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Mobile file '{fileName}.json' defines mobile '{mobile.Id}'; the file must be named after the id.");

			if (!ids.Add(mobile.Id))
				throw new GameDataException(
					$"Mobile id '{mobile.Id}' is defined more than once.");

			mobiles.Add(mobile);
		}

		return mobiles;
	}
}
