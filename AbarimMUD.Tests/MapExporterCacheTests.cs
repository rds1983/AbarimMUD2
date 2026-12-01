using AbarimMUD.Export;

namespace AbarimMUD.Tests;

public sealed class MapExporterCacheTests : IDisposable
{
	private readonly string _root =
		Path.Combine(Path.GetTempPath(), "abarim-export-tests-" + Guid.NewGuid().ToString("N"));

	private string DataDirectory => Path.Combine(_root, "Data");
	private string OutputDirectory => Path.Combine(_root, "out");

	public MapExporterCacheTests()
	{
		Directory.CreateDirectory(Path.Combine(DataDirectory, "Areas"));
		Directory.CreateDirectory(Path.Combine(DataDirectory, "Mobiles"));
		Directory.CreateDirectory(OutputDirectory);

		File.WriteAllText(
			Path.Combine(DataDirectory, "Settings.json"),
			"""{ "startingRoomId": 1 }""");

		WriteArea("Eldwood", 101);
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
			Directory.Delete(_root, recursive: true);
	}

	private void WriteArea(string name, int id)
	{
		var json = $$"""
			{
			  "name": "{{name}}",
			  "description": "Desc",
			  "roomIdRange": { "from": {{id}}, "to": {{id + 99}} },
			  "repopPeriodMinutes": 5,
			  "rooms": [
			    { "id": {{id}}, "name": "Start", "description": "Room.", "exits": {}, "mobileSpawns": [] }
			  ]
			}
			""";
		File.WriteAllText(Path.Combine(DataDirectory, "Areas", name + ".json"), json);
	}

	private string AreaFile => Path.Combine(DataDirectory, "Areas", "Eldwood.json");
	private string CacheFile => Path.Combine(OutputDirectory, "maps", "Eldwood.json");
	private string PngFile => Path.Combine(OutputDirectory, "maps", "Eldwood.png");

	[Fact]
	public void ExportAll_WritesPngAndCacheOnFirstRun()
	{
		var exporter = new MapExporter(DataDirectory, OutputDirectory);
		var written = exporter.ExportAll();

		Assert.Single(written);
		Assert.True(File.Exists(PngFile));
		Assert.True(File.Exists(CacheFile));
		Assert.Contains("lastAccess", File.ReadAllText(CacheFile));
	}

	[Fact]
	public void ExportAll_SkipsUnchangedAreaOnSecondRun()
	{
		var exporter = new MapExporter(DataDirectory, OutputDirectory);
		exporter.ExportAll();
		var pngWrite = File.GetLastWriteTimeUtc(PngFile);

		// Give the filesystem a moment so a rewrite would change the timestamp.
		Thread.Sleep(50);
		exporter.ExportAll();

		Assert.Equal(pngWrite, File.GetLastWriteTimeUtc(PngFile));
	}

	[Fact]
	public void ExportAll_RebuildsWhenAreaFileIsNewer()
	{
		var exporter = new MapExporter(DataDirectory, OutputDirectory);
		exporter.ExportAll();
		var pngWrite = File.GetLastWriteTimeUtc(PngFile);

		// Make the area newer than the cached timestamp.
		File.SetLastWriteTimeUtc(AreaFile, DateTime.UtcNow.AddMinutes(1));

		exporter.ExportAll();

		Assert.True(File.GetLastWriteTimeUtc(PngFile) >= pngWrite);
		Assert.True(File.GetLastWriteTimeUtc(CacheFile) > pngWrite);
	}

	[Fact]
	public void ExportAll_RebuildsWhenCacheMissing()
	{
		var exporter = new MapExporter(DataDirectory, OutputDirectory);
		exporter.ExportAll();
		File.Delete(CacheFile);

		exporter.ExportAll();

		Assert.True(File.Exists(CacheFile));
	}
}
