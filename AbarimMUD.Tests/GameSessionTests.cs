using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Services;

namespace AbarimMUD.Tests;

public sealed class GameSessionTests : IDisposable
{
    private readonly string _dataDirectory =
        Path.Combine(Path.GetTempPath(), "abarim-session-tests-" + Guid.NewGuid().ToString("N"));

    private readonly Game _game;
    private readonly GameStore _store;

    public GameSessionTests()
    {
        Directory.CreateDirectory(_dataDirectory);

        var world = new World(new[]
        {
            new Area
            {
                Name = "Area",
                Description = "Desc",
                RoomIdRange = new RoomIdRange(1, 10),
                RepopPeriodMinutes = 5,
                Rooms =
                {
                    new Room
                    {
                        Id = 1,
                        Name = "Meadow",
                        Description = "A grassy meadow.",
                        Exits = { [Direction.East] = 2 },
                    },
                    new Room { Id = 2, Name = "Forest", Description = "A dark forest." },
                },
            },
        });

        _game = new Game(world, new GameSettings { StartingRoomId = 1 }, Array.Empty<Account>(), Array.Empty<Player>());
        _store = new GameStore(_dataDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dataDirectory))
            Directory.Delete(_dataDirectory, recursive: true);
    }

    private string Run(string input)
    {
        var writer = new StringWriter();
        var session = new GameSession(
            _game,
            new AccountService(_game, _store),
            new PlayerService(_game, _store),
            new StringReader(input),
            writer);

        session.Run();
        return writer.ToString();
    }

    [Fact]
    public void RegisterThenLoginAndQuit()
    {
        // Register logs straight into the main menu, then log out and log back in.
        var output = Run("2\nhero\nsecret\nq\n1\nhero\nsecret\nq\nq\n");

        Assert.Contains("Account 'hero' created.", output);
        Assert.Contains("Welcome back, hero.", output);
        Assert.Contains("Goodbye.", output);
    }

    [Fact]
    public void CreatePlayerThenPlayAndMove()
    {
        var output = Run(
            "2\nhero\nsecret\n" +   // register (lands in main menu)
            "2\nAragorn\n" +        // create player
            "1\n1\n" +              // play first player
            "east\n" +              // move east
            "quit\n" +
            "q\nq\n");

        Assert.Contains("Player 'Aragorn' created with role Owner.", output);
        Assert.Contains("Meadow", output);
        Assert.Contains("Forest", output);
    }

    [Fact]
    public void QuitFromWelcomeEndsSession()
    {
        var output = Run("q\n");

        Assert.Contains("Goodbye.", output);
    }

    [Fact]
    public void LoginWithWrongPasswordIsRejected()
    {
        // Register (auto-login), log out, then attempt a bad login.
        var output = Run("2\nhero\nsecret\nq\n1\nhero\nwrong\nq\n");

        Assert.Contains("Invalid account name or password.", output);
    }

    [Fact]
    public void BlockedMoveReportsNoExit()
    {
        var output = Run(
            "2\nhero\nsecret\n" +
            "2\nAragorn\n" +
            "1\n1\n" +
            "west\n" +
            "quit\n" +
            "q\nq\n");

        Assert.Contains("You can't go west from here.", output);
    }
}
