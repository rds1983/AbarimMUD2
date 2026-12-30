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
		Directory.CreateDirectory(Path.Combine(DataDirectory, "areas"));
		Directory.CreateDirectory(Path.Combine(DataDirectory, "mobiles"));
		Directory.CreateDirectory(OutputDirectory);

		File.WriteAllText(
			Path.Combine(DataDirectory, "settings.json"),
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
			  "idRange": { "from": {{id}}, "to": {{id + 99}} },
			  "repopPeriodMinutes": 5,
			  "rooms": [
			    { "id": {{id}}, "name": "Start", "description": "Room.", "exits": {}, "mobileSpawns": [] }
			  ]
			}
			""";
		File.WriteAllText(Path.Combine(DataDirectory, "areas", name + ".json"), json);
	}

	private string AreaFile => Path.Combine(DataDirectory, "areas", "Eldwood.json");
	private string CacheFile => Path.Combine(OutputDirectory, "maps", "Eldwood.json");
	private string PngFile => Path.Combine(OutputDirectory, "maps", "Eldwood.png");

	private void WriteMobile(
		string fileName,
		string shortName,
		long? experience,
		int hitpoints,
		int minDamage,
		int maxDamage,
		int armorClass = 0,
		int damageReduction = 0)
	{
		var experienceJson = experience is null ? string.Empty : $", \"experience\": \"{experience}\"";
		var json = $$"""
			{
			  "id": "{{Path.GetFileNameWithoutExtension(fileName)}}",
			  "shortName": "{{shortName}}",
			  "description": "A mobile.",
			  "keywords": [ "{{Path.GetFileNameWithoutExtension(fileName)}}" ],
			  "level": 1,
			  "hitpoints": {{hitpoints}},
			  "armorClass": {{armorClass}},
			  "damageReduction": {{damageReduction}},
			  "attacks": [
			    {
			      "attackType": "hit",
			      "attackBonus": 0,
			      "minimumDamage": {{minDamage}},
			      "maximumDamage": {{maxDamage}}
			    }
			  ]{{experienceJson}}
			}
			""";
		File.WriteAllText(Path.Combine(DataDirectory, "mobiles", fileName), json);
	}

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

		// Make the area newer than the cached timestamp.
		File.SetLastWriteTimeUtc(AreaFile, DateTime.UtcNow.AddMinutes(1));

		var written = exporter.ExportAll();

		Assert.Single(written);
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

	[Fact]
	public void ExportAll_WritesMobileXpTableSortedFromLowestToHighest()
	{
		// XP awards: weak = 1, strong = 30, explicit = 12,345.
		WriteMobile("weak.json", "a weak thing", experience: 1, hitpoints: 1, minDamage: 1, maxDamage: 2);
		WriteMobile("strong.json", "a strong thing", experience: 30, hitpoints: 10, minDamage: 2, maxDamage: 4, armorClass: 12, damageReduction: 20);
		WriteMobile("explicit.json", "an explicit thing", experience: 12_345, hitpoints: 1000, minDamage: 10, maxDamage: 20);

		var exporter = new MapExporter(DataDirectory, OutputDirectory);
		exporter.ExportAll();

		Assert.True(File.Exists(exporter.MobilesFilePath));
		var lines = File.ReadAllLines(exporter.MobilesFilePath);
		var rows = lines
			.Where(line => line.StartsWith("| ", StringComparison.Ordinal))
			.Skip(1) // header row
			.Skip(1) // separator row
			.Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray())
			.ToList();

		Assert.Equal(3, rows.Count);
		Assert.Equal(new[] { "weak", "strong", "explicit" }, rows.Select(row => row[1]).ToArray());
		Assert.Equal(new[] { "1", "10", "1000" }, rows.Select(row => row[4]).ToArray());
		Assert.Equal(new[] { "0", "12", "0" }, rows.Select(row => row[5]).ToArray());
		Assert.Equal(new[] { "0%", "20%", "0%" }, rows.Select(row => row[6]).ToArray());
		Assert.Equal(
			new[]
			{
				"hit 1-2 (+0) x1",
				"hit 2-4 (+0) x1",
				"hit 10-20 (+0) x1",
			},
			rows.Select(row => row[7]).ToArray());
		Assert.Equal(new[] { "1", "30", "12,345" }, rows.Select(row => row[8]).ToArray());
	}
}
