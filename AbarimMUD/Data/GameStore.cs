using AbarimMUD.Model;

namespace AbarimMUD.Data;

public sealed class GameStore
{
    public GameStore(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        DataDirectory = dataDirectory;
    }

    public string DataDirectory { get; }

    public void SaveAccount(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        account.Validate();

        var path = AccountPaths.GetAccountFilePath(DataDirectory, account.Name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, GameDataSerializer.SerializeAccount(account));
    }

    public void SavePlayer(string accountName, Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        player.Validate();

        var path = AccountPaths.GetPlayerFilePath(DataDirectory, accountName, player.Name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Directory.CreateDirectory(
            AccountPaths.GetPlayerLogsDirectory(DataDirectory, accountName, player.Name));
        File.WriteAllText(path, GameDataSerializer.SerializePlayer(player));
    }
}
