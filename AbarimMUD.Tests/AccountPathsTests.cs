using AbarimMUD.Data;

namespace AbarimMUD.Tests;

public class AccountPathsTests
{
	private static readonly string DataDirectory = Path.Combine("root", "Data");

	[Fact]
	public void GetAccountFilePath_UsesFirstLetterBucket()
	{
		var path = AccountPaths.GetAccountFilePath(DataDirectory, "admin");

		Assert.Equal(
			Path.Combine("root", "Data", "Accounts", "a", "admin", "account.json"),
			path);
	}

	[Fact]
	public void GetPlayerFilePath_NestsUnderAccount()
	{
		var path = AccountPaths.GetPlayerFilePath(DataDirectory, "admin", "Hero");

		Assert.Equal(
			Path.Combine("root", "Data", "Accounts", "a", "admin", "hero", "player.json"),
			path);
	}

	[Fact]
	public void GetPlayerLogsDirectory_IsSiblingOfPlayerFile()
	{
		var directory = AccountPaths.GetPlayerLogsDirectory(DataDirectory, "admin", "Hero");

		Assert.Equal(
			Path.Combine("root", "Data", "Accounts", "a", "admin", "hero", "logs"),
			directory);
	}

	[Fact]
	public void GetPlayerLogFilePath_UsesYearMonthDayName()
	{
		var path = AccountPaths.GetPlayerLogFilePath(
			DataDirectory, "admin", "Hero", new DateOnly(2026, 12, 2));

		Assert.Equal(
			Path.Combine("root", "Data", "Accounts", "a", "admin", "hero", "logs", "2026-12-02.txt"),
			path);
	}

	[Fact]
	public void Paths_NormalizeNamesToLowercase()
	{
		Assert.Equal(
			AccountPaths.GetAccountFilePath(DataDirectory, "Admin"),
			AccountPaths.GetAccountFilePath(DataDirectory, "admin"));
	}

	[Fact]
	public void Paths_TrimWhitespace()
	{
		Assert.Equal(
			AccountPaths.GetAccountFilePath(DataDirectory, "admin"),
			AccountPaths.GetAccountFilePath(DataDirectory, "  admin  "));
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("..")]
	[InlineData(".")]
	public void Paths_RejectInvalidNames(string name)
	{
		Assert.ThrowsAny<ArgumentException>(
			() => AccountPaths.GetAccountDirectory(DataDirectory, name));
	}
}
