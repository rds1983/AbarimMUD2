using AbarimMUD.Data;

namespace AbarimMUD.Tests;

public sealed class WorldLoaderTests : IDisposable
{
    private readonly string _dataDirectory =
        Path.Combine(Path.GetTempPath(), "abarim-tests-" + Guid.NewGuid().ToString("N"));

    public WorldLoaderTests()
    {
        Directory.CreateDirectory(Path.Combine(_dataDirectory, "Areas"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_dataDirectory))
            Directory.Delete(_dataDirectory, recursive: true);
    }

    private void WriteArea(string fileName, string json) =>
        File.WriteAllText(Path.Combine(_dataDirectory, "Areas", fileName), json);

    private const string OneRoomArea = """
        {
          "name": "Loaded Area",
          "description": "Loaded from disk.",
          "roomIdRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            { "id": 1, "name": "Room", "description": "Desc.", "exits": {} }
          ]
        }
        """;

    [Fact]
    public void Load_ReadsAllAreaFiles()
    {
        WriteArea("a.json", OneRoomArea);
        WriteArea(
            "b.json",
            """
            {
              "name": "Second Area",
              "description": "Another area.",
              "roomIdRange": { "from": 11, "to": 20 },
              "repopPeriodMinutes": 10,
              "rooms": [
                { "id": 11, "name": "Room", "description": "Desc.", "exits": {} }
              ]
            }
            """);

        var world = new WorldLoader(_dataDirectory).Load();

        Assert.Equal(2, world.Areas.Count);
        Assert.Equal(2, world.Rooms.Count);
    }

    [Fact]
    public void Load_ThrowsWhenAreasDirectoryMissing()
    {
        var emptyDirectory = Path.Combine(_dataDirectory, "Missing");
        Directory.CreateDirectory(emptyDirectory);

        Assert.Throws<GameDataException>(() => new WorldLoader(emptyDirectory).Load());
    }

    [Fact]
    public void Load_ThrowsWhenNoAreaFilesExist()
    {
        Assert.Throws<GameDataException>(() => new WorldLoader(_dataDirectory).Load());
    }
}
