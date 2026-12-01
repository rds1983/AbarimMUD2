using System.Text;
using AbarimMUD.Data;
using AbarimMUD.Model;
using MUDMapBuilder;

namespace AbarimMUD.Export;

public sealed class MapExporter
{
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

	/// <summary>
	/// Exports a PNG map for every area file and returns the written paths.
	/// </summary>
	public IReadOnlyList<string> ExportAll()
	{
		var world = new WorldLoader(_dataDirectory).Load();
		var settings = new GameLoader(_dataDirectory).LoadSettings();
		var mobiles = new MobileLoader(_dataDirectory).Load()
			.ToDictionary(m => m.Id, m => m, StringComparer.OrdinalIgnoreCase);
		Directory.CreateDirectory(MapsDirectory);

		var written = new List<string>();
		foreach (var area in world.Areas)
		{
			var path = ExportArea(area, settings.StartingRoomId, mobiles);
			if (path is not null)
				written.Add(path);
		}

		return written;
	}

	private string? ExportArea(
		Area area,
		int spawnRoomId,
		IReadOnlyDictionary<string, Mobile> mobiles)
	{
		_log($"Building map for area '{area.Name}' ({area.Rooms.Count} rooms)...");

		var mapArea = AreaMapConverter.ToMapArea(area, spawnRoomId, mobiles);
		var project = new MMBProject(mapArea, new BuildOptions());
		var result = MapBuilder.MultiRun(project, _log);

		if (result.ResultType != ResultType.Success)
		{
			_log($"  Failed: {result.ResultType}.");
			return null;
		}

		var image = result.Last.BuildPng(addDebugInfo: false, colorizeConnectionIssues: false);
		var path = Path.Combine(MapsDirectory, SanitizeFileName(area.Name) + ".png");
		File.WriteAllBytes(path, image.PngData);

		_log($"  Wrote {path}.");
		return path;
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
}
