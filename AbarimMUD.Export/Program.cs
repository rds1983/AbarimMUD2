using AbarimMUD.Data;
using AbarimMUD.Export;

if (args.Length != 2)
{
	System.Console.Error.WriteLine("Usage: AbarimMUD.Export <data-directory> <output-directory>");
	return 1;
}

try
{
	var dataDirectory = Path.GetFullPath(args[0]);
	var outputDirectory = Path.GetFullPath(args[1]);

	if (!Directory.Exists(dataDirectory))
		throw new GameDataException($"Data directory '{dataDirectory}' does not exist.");

	var exporter = new MapExporter(dataDirectory, outputDirectory, System.Console.WriteLine);
	var written = exporter.ExportAll();

	System.Console.WriteLine($"Exported {written.Count} map(s) to {exporter.MapsDirectory}.");
	System.Console.WriteLine($"Wrote mobile XP table to {exporter.MobilesFilePath}.");
}
catch (GameDataException ex)
{
	System.Console.Error.WriteLine($"Failed to load game data: {ex.Message}");
	return 1;
}

return 0;
