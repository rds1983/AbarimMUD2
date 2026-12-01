using System.Text.Json;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

public static class GameDataSerializer
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            WriteIndented = true,
        };

        return options;
    }

    public static Area DeserializeArea(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        Area? area;
        try
        {
            area = JsonSerializer.Deserialize<Area>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new GameDataException($"Area JSON is invalid: {ex.Message}", ex);
        }

        return area ?? throw new GameDataException("Area JSON was empty.");
    }

    public static string SerializeArea(Area area)
    {
        ArgumentNullException.ThrowIfNull(area);
        return JsonSerializer.Serialize(area, Options);
    }
}
