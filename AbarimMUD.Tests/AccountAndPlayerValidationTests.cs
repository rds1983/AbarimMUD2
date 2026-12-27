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
		Account = new Account { Name = "tester" },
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

	[Theory]
	[InlineData("1")]      // too short and numeric
	[InlineData("12")]     // purely numeric
	[InlineData("1abc")]   // must start with a letter
	[InlineData("a-")]     // letters and digits only
	[InlineData("a")]      // too short
	public void Account_RejectsInvalidNames(string name)
	{
		var account = CreateValidAccount();
		account.Name = name;

		Assert.Throws<GameDataException>(account.Validate);
	}

	[Theory]
	[InlineData("rds")]
	[InlineData("rds2")]
	[InlineData("Aragorn")]
	public void Account_AcceptsNamesStartingWithALetter(string name)
	{
		var account = CreateValidAccount();
		account.Name = name;

		account.Validate();
		Assert.Equal(name, account.Name);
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

	[Fact]
	public void Player_DefaultLevelIsOne()
	{
		Assert.Equal(1, new Player().Level);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void Player_RejectsLevelBelowOne(int level)
	{
		var player = CreateValidPlayer();
		player.Level = level;

		Assert.Throws<GameDataException>(player.Validate);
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
		player.Account = new Account { Name = "" };

		Assert.Throws<GameDataException>(player.Validate);
	}

	[Fact]
	public void GameSettings_RejectsNonPositiveStartingRoomId()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 0  }};

		Assert.Throws<GameDataException>(settings.Validate);
	}

	[Fact]
	public void GameSettings_DefaultPortIsValid()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1  }};

		settings.Validate();

		Assert.Equal(GameSettings.DefaultPort, settings.Port);
		Assert.Equal(
			GameSettings.DefaultRegenPercentPerMinute,
			settings.HitpointsRegenPercentPerMinute);
		Assert.Equal(
			GameSettings.DefaultRegenPercentPerMinute,
			settings.ManaRegenPercentPerMinute);
		Assert.Equal(
			GameSettings.DefaultRegenPercentPerMinute,
			settings.MovesRegenPercentPerMinute);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(101)]
	public void GameSettings_RejectsInvalidRegenPercent(int percent)
	{
		var settings = new GameSettings
		{
			StartingRoom = new Room { Id = 1 },
			HitpointsRegenPercentPerMinute = percent,
		};

		Assert.Throws<GameDataException>(settings.Validate);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	[InlineData(65536)]
	public void GameSettings_RejectsInvalidPort(int port)
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 }, Port = port };

		Assert.Throws<GameDataException>(settings.Validate);
	}

	[Fact]
	public void GameSettings_DefaultUnarmedDamageIsValid()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 } };

		settings.Validate();

		Assert.Equal(GameSettings.DefaultUnarmedMinDamage, settings.UnarmedMinDamage);
		Assert.Equal(GameSettings.DefaultUnarmedMaxDamage, settings.UnarmedMaxDamage);
	}

	[Theory]
	[InlineData(0, 4)]
	[InlineData(3, 2)]
	public void GameSettings_RejectsInvalidUnarmedDamage(int min, int max)
	{
		var settings = new GameSettings
		{
			StartingRoom = new Room { Id = 1 },
			UnarmedMinDamage = min,
			UnarmedMaxDamage = max,
		};

		Assert.Throws<GameDataException>(settings.Validate);
	}

	[Fact]
	public void GameSettings_PlayerKillingIsOffByDefault()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 } };

		settings.Validate();

		Assert.False(GameSettings.DefaultEnablePlayerKilling);
		Assert.False(settings.EnablePlayerKilling);
	}

	[Fact]
	public void GameSettings_NpcWanderChanceDefaults()
	{
		var settings = new GameSettings { StartingRoom = new Room { Id = 1 } };

		settings.Validate();

		Assert.Equal(GameSettings.DefaultNpcWanderChance, settings.NpcWanderChance);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(101)]
	public void GameSettings_RejectsInvalidNpcWanderChance(int chance)
	{
		var settings = new GameSettings
		{
			StartingRoom = new Room { Id = 1 },
			NpcWanderChance = chance,
		};

		Assert.Throws<GameDataException>(settings.Validate);
	}
}
