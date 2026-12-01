using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD;

public sealed class WorldLoader
{
    private const string AreasFolderName = "Areas";

    public WorldLoader(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        DataDirectory = dataDirectory;
    }

    public string DataDirectory { get; }

    public World Load()
    {
        var areasDirectory = Path.Combine(DataDirectory, AreasFolderName);
        if (!Directory.Exists(areasDirectory))
            throw new GameDataException($"Areas directory '{areasDirectory}' does not exist.");

        var areas = new List<Area>();
        foreach (var file in Directory.EnumerateFiles(areasDirectory, "*.json"))
        {
            areas.Add(GameDataSerializer.DeserializeArea(File.ReadAllText(file)));
        }

        if (areas.Count == 0)
            throw new GameDataException($"No area files were found in '{areasDirectory}'.");

        return new World(areas);
    }
}
