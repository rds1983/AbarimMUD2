using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Makes aggressive, idle mobiles attack living players in their room unless those players
/// have ignore aggro enabled. The mobile announces the attack and then runs the normal
/// <c>kill</c> command on the first eligible player, so the fight and its opening round follow
/// the standard rules.
/// </summary>
public sealed class MobileAggroActivity : BaseActivity
{
	/// <summary>Checked every two seconds.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(2);

	public override void Run()
	{
		var game = GameContext.Game;
		var killCommand = new KillCommand();
		var connection = new TextConnection(new StringReader(string.Empty), new StringWriter());

		foreach (var mobile in game.MobileInstances)
		{
			if (!mobile.IsAlive || !mobile.IsInWorld || mobile.IsFighting)
				continue;

			if ((mobile.Definition.Flags & MobileFlags.Aggressive) == 0)
				continue;

			var room = mobile.CurrentRoom;
			if (room is null)
				continue;

			foreach (var player in game.GetRoomPlayers(room))
			{
				if (!player.IsAlive || player.IgnoreAggro)
					continue;

				player.Session?.SendExternal($"{mobile.Name} screams and attacks you!");
				foreach (var other in game.GetRoomPlayers(room))
				{
					if (ReferenceEquals(other, player))
						continue;

					other.Session?.SendExternal(
						$"{mobile.Name} screams and attacks {player.Name}!");
				}

				var context = new CommandContext(
					mobile,
					"kill",
					player.Name,
					connection,
					_ => { });
				killCommand.Execute(context);
				break;
			}
		}
	}
}
