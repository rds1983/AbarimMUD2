using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Data;
using AbarimMUD.Model;
using MUDMapBuilder;

namespace AbarimMUD.Export;

public sealed class MapExporter
{
	private static readonly JsonSerializerOptions CacheJsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		WriteIndented = true,
	};

	private readonly string _dataDirectory;
	private readonly string _outputDirectory;
	private readonly Action<string> _log;

	public MapExporter(string dataDirectory, string outputDirectory, Action<string>? log = null)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

		_dataDirectory = dataDirectory;
		_outputDirectory = outputDirectory;
		_log = log ?? (_ => { });
	}

	public string MapsDirectory => Path.Combine(_outputDirectory, "maps");

	/// <summary>Path of the generated Markdown table of every mobile and its XP award.</summary>
	public string MobilesFilePath => Path.Combine(_outputDirectory, "mobiles.md");

	/// <summary>
	/// Exports a PNG map for every area file and returns the written paths. A map is only
	/// regenerated when its cache file is missing or the area file changed since the map
	/// was last built.
	/// </summary>
	public IReadOnlyList<string> ExportAll()
	{
		var areasDirectory = Path.Combine(_dataDirectory, "areas");
		if (!Directory.Exists(areasDirectory))
			throw new GameDataException($"Areas directory '{areasDirectory}' does not exist.");

		var sources = LoadAreas(areasDirectory);
		if (sources.Count == 0)
			throw new GameDataException($"No area files were found in '{areasDirectory}'.");

		var world = new World(sources.Select(s => s.Area));
		var settings = new GameLoader(_dataDirectory).LoadSettings();
		var mobiles = new MobileLoader(_dataDirectory).Load()
			.ToDictionary(m => m.Id, m => m, StringComparer.OrdinalIgnoreCase);
		var roomAreas = BuildRoomAreaMap(world);
		var allRooms = world.Rooms;
		Directory.CreateDirectory(MapsDirectory);

		var written = new List<string>();
		foreach (var (file, area) in sources)
		{
			var path = ExportArea(file, area, settings.StartingRoom.Id, mobiles, roomAreas, allRooms);
			if (path is not null)
				written.Add(path);
		}

		WriteMobileTable(mobiles.Values, MobilesFilePath);
		_log($"Wrote {MobilesFilePath}.");

		return written;
	}

	/// <summary>
	/// Writes a Markdown table listing every mobile and its effective XP award, ordered from
	/// lowest to highest XP.
	/// </summary>
	private static void WriteMobileTable(IEnumerable<Mobile> mobiles, string path)
	{
		var rows = mobiles
			.Select(mobile => (Mobile: mobile, Xp: mobile.CalculateXpAward()))
			.OrderBy(row => row.Xp)
			.ThenBy(row => row.Mobile.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();

		var builder = new StringBuilder();
		builder.AppendLine("# Mobiles");
		builder.AppendLine();
		builder.AppendLine("| Id | Short name | Level | HP | AC | Damage reduction | Attacks | XP |");
		builder.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | --- | ---: |");
		foreach (var (mobile, xp) in rows)
		{
			var shortName = mobile.ShortName.Replace("|", "\\|", StringComparison.Ordinal);
			var attacks = string.Join(
				"; ",
				mobile.Attacks.Select(attack =>
					$"{attack.AttackType.ToString().ToLowerInvariant()} " +
					$"{attack.MinimumDamage}-{attack.MaximumDamage} " +
					$"(+{attack.AttackBonus}) x{attack.Count}"));
			builder.AppendLine(
				$"| {mobile.Id} | {shortName} | {mobile.Level} | " +
				$"{mobile.Hitpoints} | {mobile.ArmorClass} | {mobile.DamageReduction}% | " +
				$"{attacks} | {LongJsonConverter.Format(xp)} |");
		}

		File.WriteAllText(path, builder.ToString());
	}

	private static List<(string File, Area Area)> LoadAreas(string areasDirectory)
	{
		var sources = new List<(string, Area)>();
		foreach (var file in Directory.EnumerateFiles(areasDirectory, "*.json").OrderBy(f => f))
		{
			var area = GameDataSerializer.DeserializeArea(File.ReadAllText(file));
			sources.Add((file, area));
		}

		return sources;
	}

	/// <summary>
	/// Maps every room id to the name of the area that contains it, so the exporter can
	/// recognise exits that lead into a different area.
	/// </summary>
	private static Dictionary<int, string> BuildRoomAreaMap(World world)
	{
		var map = new Dictionary<int, string>();
		foreach (var area in world.Areas)
		{
			foreach (var room in area.Rooms)
				map[room.Id] = area.Name;
		}

		return map;
	}

	private string? ExportArea(
		string areaFile,
		Area area,
		int spawnRoomId,
		IReadOnlyDictionary<string, Mobile> mobiles,
		IReadOnlyDictionary<int, string> roomAreas,
		IReadOnlyDictionary<int, Room> allRooms)
	{
		var fileBase = SanitizeFileName(area.Name);
		var pngPath = Path.Combine(MapsDirectory, fileBase + ".png");
		var cachePath = Path.Combine(MapsDirectory, fileBase + ".json");

		var areaLastWrite = File.GetLastWriteTimeUtc(areaFile);
		if (File.Exists(pngPath) && IsUpToDate(cachePath, areaLastWrite))
		{
			_log($"Area '{area.Name}' unchanged, keeping {pngPath}.");
			return pngPath;
		}

		_log($"Building map for area '{area.Name}' ({area.Rooms.Count} rooms)...");

		var mapArea = AreaMapConverter.ToMapArea(area, spawnRoomId, mobiles, roomAreas, allRooms);
		var project = new MMBProject(mapArea, new BuildOptions());
		var result = MapBuilder.MultiRun(project, _log);

		if (result.ResultType != ResultType.Success)
		{
			_log($"  Failed: {result.ResultType}.");
			return null;
		}

		var image = result.Last.BuildPng(addDebugInfo: false, colorizeConnectionIssues: false);
		File.WriteAllBytes(pngPath, image.PngData);
		WriteCache(cachePath, areaLastWrite);

		_log($"  Wrote {pngPath}.");
		return pngPath;
	}

	private static bool IsUpToDate(string cachePath, DateTime areaLastWrite)
	{
		if (!File.Exists(cachePath))
			return false;

		try
		{
			var entry = JsonSerializer.Deserialize<MapCacheEntry>(
				File.ReadAllText(cachePath),
				CacheJsonOptions);

			// Rebuild when the area file has been modified after the stored timestamp.
			return entry is not null && areaLastWrite <= entry.LastAccess;
		}
		catch (JsonException)
		{
			// A corrupt cache file just means "rebuild".
			return false;
		}
	}

	private static void WriteCache(string cachePath, DateTime areaLastWrite)
	{
		var entry = new MapCacheEntry { LastAccess = areaLastWrite };
		File.WriteAllText(cachePath, JsonSerializer.Serialize(entry, CacheJsonOptions));
	}

	private static string SanitizeFileName(string name)
	{
		var invalid = Path.GetInvalidFileNameChars();
		var builder = new StringBuilder(name.Length);
		foreach (var ch in name)
			builder.Append(invalid.Contains(ch) ? '_' : ch);

		var sanitized = builder.ToString().Trim();
		return sanitized.Length == 0 ? "area" : sanitized;
	}

	private sealed class MapCacheEntry
	{
		[JsonPropertyName("lastAccess")]
		public DateTime LastAccess { get; set; }
	}
}