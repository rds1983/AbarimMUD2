using System.Runtime.CompilerServices;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

/// <summary>
/// Installs a default game context once, before any test runs. Tests that need specific
/// settings still replace <see cref="GameContext.Game"/> in their own setup, but a test that
/// reads player stats (which need the game settings) never depends on which class ran first.
/// </summary>
internal static class TestSetup
{
	[ModuleInitializer]
	internal static void Initialize()
	{
		GameContext.Game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { new Room { Id = 1, Name = "Room", Description = "A room." } },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
	}
}
