using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Serialization;

/// <summary>
/// Loads mobile definitions from <c>Data/Mobiles/</c>, one mobile per JSON file.
/// </summary>
public sealed class MobileLoader
{
	private const string MobilesFolderName = "Mobiles";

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

			if (!ids.Add(mobile.Id))
				throw new GameDataException(
					$"Mobile id '{mobile.Id}' is defined more than once.");

			mobiles.Add(mobile);
		}

		return mobiles;
	}
}
