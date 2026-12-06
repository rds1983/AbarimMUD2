using AbarimMUD.Console;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class PromptRendererTests
{
	private static PlayerInstance CreatePlayer(int maxHitpoints = 100, int maxMana = 100)
	{
		var player = new PlayerInstance(
			new Player
			{
				Name = "Aragorn",
				Account = new Account { Name = "acct" },
				Class = new PlayerClass
				{
					StartingHitpoints = maxHitpoints,
					StartingMana = maxMana,
					StartingMoves = 0,
				},
			},
			new Room { Id = 1, Name = "Meadow", Description = "A meadow." });

		player.RestoreAll();
		return player;
	}

	[Theory]
	[InlineData(10, 100, "\u001b[31m")]   // below 25% is red
	[InlineData(40, 100, "\u001b[1;31m")] // below 50% is bold red
	[InlineData(70, 100, "\u001b[33m")]   // below 75% is yellow
	[InlineData(90, 100, "\u001b[32m")]   // nearly full is green
	public void Render_ColorsManaByPercentage(int remaining, int max, string expectedColor)
	{
		var player = CreatePlayer(maxMana: max);
		player.TrySpendMana(max - remaining);

		var rendered = PromptRenderer.Render(player, supportsColor: true);

		Assert.Contains($"{expectedColor}{remaining}\u001b[0m\u001b[37mma\u001b[0m", rendered);
	}

	[Fact]
	public void Render_FullHitpointsAreGreen()
	{
		var player = CreatePlayer(maxHitpoints: 100);

		var rendered = PromptRenderer.Render(player, supportsColor: true);

		Assert.Contains("\u001b[32m100\u001b[0m\u001b[37mhp\u001b[0m", rendered);
	}

	[Fact]
	public void Render_ZeroMaximumIsTreatedAsFull()
	{
		// StartingMoves is 0, so moves read as full (green) rather than empty.
		var player = CreatePlayer();

		var rendered = PromptRenderer.Render(player, supportsColor: true);

		Assert.Contains("\u001b[32m0\u001b[0m\u001b[37mmv\u001b[0m", rendered);
	}

	[Fact]
	public void Render_NoColorKeepsPlainText()
	{
		var player = CreatePlayer(maxHitpoints: 100);

		var rendered = PromptRenderer.Render(player, supportsColor: false);

		Assert.StartsWith("100hp", rendered);
		Assert.Equal("100hp 100ma 0mv ->", rendered);
	}
}
