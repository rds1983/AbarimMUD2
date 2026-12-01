using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Player
{
    public string Name { get; set; } = string.Empty;

    [JsonIgnore]
    public string AccountName { get; set; } = string.Empty;

    public Role Role { get; set; } = Role.Player;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new GameDataException("Player name must not be empty.");

        if (string.IsNullOrWhiteSpace(AccountName))
            throw new GameDataException($"Player '{Name}' must link to an account.");

        if (!Enum.IsDefined(this.Role))
            throw new GameDataException($"Player '{Name}' has an unknown role '{this.Role}'.");
    }
}
