using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Moves idle, non-sentinel mobiles around their current area by chance. Each run rolls the
/// configured wander chance for every eligible mobile, picks a random direction, and moves
/// it only when that exit exists and stays inside the same area.
/// </summary>
public sealed class MobileWanderActivity : BaseActivity
{
	private static readonly Direction[] Directions =
	{
		Direction.North,
		Direction.East,
		Direction.South,
		Direction.West,
		Direction.Up,
		Direction.Down,
	};

	private readonly Random _random;

	public MobileWanderActivity(Random? random = null)
	{
		_random = random ?? Random.Shared;
	}

	/// <summary>Runs every 30 seconds.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(30);

	public override void Run()
	{
		var game = GameContext.Game;
		var chance = game.Settings.NpcWanderChance;
		if (chance <= 0)
			return;

		var moveCommand = new MoveCommand();
		var connection = new TextConnection(new StringReader(string.Empty), new StringWriter());

		foreach (var mobile in game.MobileInstances)
		{
			if (!mobile.IsAlive || !mobile.IsInWorld || mobile.IsFighting)
				continue;

			if ((mobile.Definition.Flags & MobileFlags.Sentinel) != 0)
				continue;

			if (_random.Next(100) >= chance)
				continue;

			var room = mobile.CurrentRoom;
			if (room is null)
				continue;

			var direction = Directions[_random.Next(Directions.Length)];
			if (!room.Exits.TryGetValue(direction, out var destination))
				continue;

			if (!ReferenceEquals(destination.Area, room.Area))
				continue;

			var context = new CommandContext(
				mobile,
				direction.ToString().ToLowerInvariant(),
				string.Empty,
				connection,
				_ => { });
			moveCommand.Execute(context);
		}
	}
}
