using AbarimMUD.Model;
using AbarimMUD.Services;
using NLog;

namespace AbarimMUD.Console;

public sealed class GameSession
{
    private readonly Game _game;
    private readonly AccountService _accounts;
    private readonly PlayerService _players;
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public GameSession(
        Game game,
        AccountService accounts,
        PlayerService players,
        TextReader input,
        TextWriter output)
    {
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        _players = players ?? throw new ArgumentNullException(nameof(players));
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    public static string[] Commands { get; } =
    {
        "login", "register", "players", "create", "play", "quit",
        "north", "south", "east", "west", "up", "down",
    };

    public void Run()
    {
        while (true)
        {
            if (!ShowWelcomeMenu(out var account))
                return;

            RunAccountMenu(account!);
        }
    }

    private bool ShowWelcomeMenu(out Account? account)
    {
        account = null;

        while (true)
        {
            _output.WriteLine();
            _output.WriteLine("== AbarimMUD ==");
            _output.WriteLine("1) Log in");
            _output.WriteLine("2) Register");
            _output.WriteLine("q) Quit");
            _output.Write("> ");

            switch (ReadCommand())
            {
                case null:
                    _output.WriteLine("Goodbye.");
                    return false;
                case "1" or "login" or "l":
                    account = PromptForAccount();
                    if (account is not null)
                        return true;
                    break;
                case "2" or "register" or "r":
                    account = RegisterAccount();
                    if (account is not null)
                        return true;
                    break;
                case "q" or "quit" or "exit":
                    _output.WriteLine("Goodbye.");
                    return false;
                case "":
                    break;
                default:
                    _output.WriteLine("Unknown command.");
                    break;
            }
        }
    }

    private Account? RegisterAccount()
    {
        var name = Prompt("Account name (blank to cancel): ");
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var password = Prompt("Password: ");

        try
        {
            var account = _accounts.Register(name, password);
            _output.WriteLine($"Account '{account.Name}' created.");
            _logger.Info("Account '{Account}' registered.", account.Name);
            return account;
        }
        catch (GameActionException ex)
        {
            _output.WriteLine(ex.Message);
            return null;
        }
    }

    private Account? PromptForAccount()
    {
        var name = Prompt("Account name (blank to cancel): ");
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var password = Prompt("Password: ");

        try
        {
            var account = _accounts.Login(name, password);
            _logger.Info("Account '{Account}' logged in.", account.Name);
            _output.WriteLine($"Welcome back, {account.Name}.");
            return account;
        }
        catch (GameActionException ex)
        {
            _output.WriteLine(ex.Message);
            return null;
        }
    }

    private void RunAccountMenu(Account account)
    {
        while (true)
        {
            _output.WriteLine();
            _output.WriteLine($"== Main menu ({account.Name}) ==");
            _output.WriteLine("1) Play an existing player");
            _output.WriteLine("2) Create a new player");
            _output.WriteLine("q) Log out");
            _output.Write("> ");

            switch (ReadCommand())
            {
                case null or "q" or "quit" or "logout":
                    _output.WriteLine("Logged out.");
                    return;
                case "1" or "play":
                    PlayExistingPlayer(account);
                    break;
                case "2" or "create":
                    CreatePlayer(account);
                    break;
                case "":
                    break;
                default:
                    _output.WriteLine("Unknown command.");
                    break;
            }
        }
    }

    private void CreatePlayer(Account account)
    {
        var name = Prompt("New player name: ");

        try
        {
            var player = _players.CreatePlayer(account, name);
            _output.WriteLine($"Player '{player.Name}' created with role {player.Role}.");
        }
        catch (GameActionException ex)
        {
            _output.WriteLine(ex.Message);
        }
    }

    private void PlayExistingPlayer(Account account)
    {
        var players = _players.GetPlayers(account);
        if (players.Count == 0)
        {
            _output.WriteLine("You have no players yet. Create one first.");
            return;
        }

        _output.WriteLine("Your players:");
        for (var i = 0; i < players.Count; i++)
            _output.WriteLine($"  {i + 1}) {players[i].Name} ({players[i].Role})");

        var selection = Prompt("Choose a player (blank to go back): ");
        if (string.IsNullOrWhiteSpace(selection))
            return;

        Player? selected;
        if (int.TryParse(selection, out var index) && index >= 1 && index <= players.Count)
        {
            selected = players[index - 1];
        }
        else if (!_game.TryGetPlayer(selection, out selected)
                 || !string.Equals(selected.AccountName, account.Name, StringComparison.OrdinalIgnoreCase))
        {
            _output.WriteLine("No such player.");
            return;
        }

        _logger.Info("Player '{Player}' started by account '{Account}'.", selected.Name, account.Name);
        PlayGame(selected);
    }

    private void PlayGame(Player player)
    {
        var room = _game.GetStartingRoom();
        ShowRoom(player, room);

        while (true)
        {
            var command = ReadCommand();
            if (command is null)
                return;

            if (command.Length == 0)
                continue;

            if (command is "q" or "quit" or "logout")
            {
                _output.WriteLine("You return to the main menu.");
                return;
            }

            if (!DirectionParser.TryParse(command, out var direction))
            {
                _output.WriteLine("Unknown command. Try a direction (north, south, east, west, up, down) or 'quit'.");
                continue;
            }

            try
            {
                room = Movement.Move(_game.World, room, direction);
                ShowRoom(player, room);
            }
            catch (GameActionException ex)
            {
                _output.WriteLine(ex.Message);
            }
        }
    }

    private void ShowRoom(Player player, Room room)
    {
        _output.WriteLine();
        _output.WriteLine(room.Name);
        _output.WriteLine(room.Description);

        var exitNames = room.Exits.Keys
            .OrderBy(d => d)
            .Select(d => d.ToString().ToLowerInvariant())
            .ToList();

        _output.WriteLine(exitNames.Count == 0
            ? "Exits: none."
            : $"Exits: {string.Join(", ", exitNames)}.");

        _output.WriteLine($"{player.Name} is here.");
    }

    private string Prompt(string label)
    {
        _output.Write(label);
        return _input.ReadLine()?.Trim() ?? string.Empty;
    }

    private string? ReadCommand()
    {
        var line = _input.ReadLine();
        return line?.Trim().ToLowerInvariant();
    }
}
