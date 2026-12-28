using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Handles mobile aggro every second. Aggro mobiles attack an eligible player immediately.
/// Protective mobiles pick a target, issue three escalating warnings four seconds apart,
/// and attack if the target remains after a further four seconds.
/// </summary>
public sealed class MobileAggroActivity : BaseActivity
{
	private const int WarningIntervalSeconds = 4;
	private const int MaximumWarnings = 3;
	private const int PeaceResetSeconds = 4;

	private readonly Random _random;

	public MobileAggroActivity(Random? random = null)
	{
		_random = random ?? Random.Shared;
	}

	/// <summary>Checked every second.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;
		var killCommand = new KillCommand();
		var connection = new TextConnection(new StringReader(string.Empty), new StringWriter());

		foreach (var mobile in game.MobileInstances)
		{
			if (!mobile.IsAlive || !mobile.IsInWorld || mobile.IsFighting)
			{
				mobile.ProtectiveState = null;
				continue;
			}

			switch (mobile.Definition.AggroType)
			{
				case AggroType.None:
					mobile.ProtectiveState = null;
					break;

				case AggroType.Aggro:
					mobile.ProtectiveState = null;
					RunAggro(game, mobile, killCommand, connection);
					break;

				case AggroType.Protective:
					RunProtective(game, mobile, killCommand, connection);
					break;
			}
		}
	}

	private static bool IsEligible(Player player) => player.IsAlive && !player.IgnoreAggro;

	private static void RunAggro(
		Game game,
		MobileInstance mobile,
		KillCommand killCommand,
		TextConnection connection)
	{
		if (mobile.CurrentRoom is not { } room)
			return;

		foreach (var player in game.GetRoomPlayers(room))
		{
			if (!IsEligible(player))
				continue;

			Attack(game, mobile, player, killCommand, connection);
			break;
		}
	}

	private void RunProtective(
		Game game,
		MobileInstance mobile,
		KillCommand killCommand,
		TextConnection connection)
	{
		if (mobile.CurrentRoom is not { } room)
		{
			mobile.ProtectiveState = null;
			return;
		}

		var eligible = game.GetRoomPlayers(room).Where(IsEligible).ToList();
		var fightingPlayer = eligible.FirstOrDefault(player => player.IsFighting);
		if (fightingPlayer is not null)
		{
			mobile.ProtectiveState = null;
			Attack(game, mobile, fightingPlayer, killCommand, connection);
			return;
		}

		if (mobile.ProtectiveState is not { } state)
		{
			if (eligible.Count == 0)
				return;

			state = new ProtectiveState();
			mobile.ProtectiveState = state;
			SelectTarget(game, mobile, state, eligible);
			return;
		}

		if (eligible.Count == 0)
		{
			state.EmptySeconds++;
			if (state.EmptySeconds >= PeaceResetSeconds)
				mobile.ProtectiveState = null;
			return;
		}

		state.EmptySeconds = 0;
		if (state.Target is null || !eligible.Contains(state.Target))
		{
			SelectTarget(game, mobile, state, eligible);
			return;
		}

		state.SecondsSinceWarning++;
		if (state.SecondsSinceWarning < WarningIntervalSeconds)
			return;

		state.SecondsSinceWarning = 0;
		if (state.Warnings < MaximumWarnings)
		{
			state.Warnings++;
			SendWarning(game, mobile, state.Target, state.Warnings);
			return;
		}

		Attack(game, mobile, state.Target, killCommand, connection);
		mobile.ProtectiveState = null;
	}

	private void SelectTarget(
		Game game,
		MobileInstance mobile,
		ProtectiveState state,
		IReadOnlyList<Player> eligible)
	{
		state.Target = eligible[_random.Next(eligible.Count)];
		state.Warnings = 1;
		state.SecondsSinceWarning = 0;
		state.EmptySeconds = 0;
		SendWarning(game, mobile, state.Target, state.Warnings);
	}

	private static void SendWarning(
		Game game,
		MobileInstance mobile,
		Player target,
		int warningNumber)
	{
		var order = warningNumber switch
		{
			1 => "first",
			2 => "second",
			_ => "third and final",
		};
		var verb = warningNumber switch
		{
			1 => "growls low",
			2 => "snarls sharply",
			_ => "bares its teeth",
		};

		target.Session?.SendExternal(
			$"{mobile.Name} {verb} at you - {order} warning.");
		if (mobile.CurrentRoom is not { } room)
			return;

		foreach (var other in game.GetRoomPlayers(room))
		{
			if (ReferenceEquals(other, target))
				continue;

			other.Session?.SendExternal(
				$"{mobile.Name} {verb} at {target.Name} - {order} warning.");
		}
	}

	private static void Attack(
		Game game,
		MobileInstance mobile,
		Player target,
		KillCommand killCommand,
		TextConnection connection)
	{
		target.Session?.SendExternal($"{mobile.Name} attacks you!");
		if (mobile.CurrentRoom is { } room)
		{
			foreach (var other in game.GetRoomPlayers(room))
			{
				if (ReferenceEquals(other, target))
					continue;

				other.Session?.SendExternal(
					$"{mobile.Name} attacks {target.Name}!");
			}
		}

		var context = new CommandContext(
			mobile,
			"kill",
			target.Name,
			connection,
			_ => { });
		killCommand.Execute(context);
	}
}
