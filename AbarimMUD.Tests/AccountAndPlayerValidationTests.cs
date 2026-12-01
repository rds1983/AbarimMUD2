using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class AccountAndPlayerValidationTests
{
    private static Account CreateValidAccount()
    {
        var account = new Account { Name = "tester" };
        account.SetPassword("secret");
        return account;
    }

    private static Player CreateValidPlayer() => new()
    {
        Name = "Hero",
        AccountName = "tester",
        Role = Role.Player,
    };

    [Fact]
    public void Account_Validates()
    {
        CreateValidAccount().Validate();
    }

    [Fact]
    public void Account_VerifyPasswordWorks()
    {
        var account = CreateValidAccount();

        Assert.True(account.VerifyPassword("secret"));
        Assert.False(account.VerifyPassword("nope"));
    }

    [Fact]
    public void Account_DoesNotStorePlaintextPassword()
    {
        var account = CreateValidAccount();

        Assert.NotEqual("secret", account.PasswordHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Account_RejectsEmptyName(string name)
    {
        var account = CreateValidAccount();
        account.Name = name;

        Assert.Throws<GameDataException>(account.Validate);
    }

    [Fact]
    public void Account_RejectsInvalidPasswordHash()
    {
        var account = CreateValidAccount();
        account.PasswordHash = "plaintext";

        Assert.Throws<GameDataException>(account.Validate);
    }

    [Fact]
    public void Player_Validates()
    {
        CreateValidPlayer().Validate();
    }

    [Fact]
    public void Player_DefaultRoleIsPlayer()
    {
        Assert.Equal(Role.Player, new Player().Role);
    }

    [Theory]
    [InlineData(Role.Player)]
    [InlineData(Role.Builder)]
    [InlineData(Role.Admin)]
    [InlineData(Role.Owner)]
    public void Player_AcceptsEachRole(Role role)
    {
        var player = CreateValidPlayer();
        player.Role = role;

        player.Validate();
    }

    [Fact]
    public void Player_RejectsUnknownRole()
    {
        var player = CreateValidPlayer();
        player.Role = (Role)42;

        Assert.Throws<GameDataException>(player.Validate);
    }

    [Fact]
    public void Player_RejectsEmptyName()
    {
        var player = CreateValidPlayer();
        player.Name = "";

        Assert.Throws<GameDataException>(player.Validate);
    }

    [Fact]
    public void Player_RejectsMissingAccountLink()
    {
        var player = CreateValidPlayer();
        player.AccountName = "";

        Assert.Throws<GameDataException>(player.Validate);
    }

    [Fact]
    public void GameSettings_RejectsNonPositiveStartingRoomId()
    {
        var settings = new GameSettings { StartingRoomId = 0 };

        Assert.Throws<GameDataException>(settings.Validate);
    }

    [Fact]
    public void GameSettings_DefaultPortIsValid()
    {
        var settings = new GameSettings { StartingRoomId = 1 };

        settings.Validate();

        Assert.Equal(GameSettings.DefaultPort, settings.Port);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    public void GameSettings_RejectsInvalidPort(int port)
    {
        var settings = new GameSettings { StartingRoomId = 1, Port = port };

        Assert.Throws<GameDataException>(settings.Validate);
    }
}
