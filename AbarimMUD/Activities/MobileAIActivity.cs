using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Activities;

/// <summary>
/// Handles mobile behavior. Each run, every mobile chooses one action: aggro and protective
/// mobiles react to eligible players, and otherwise an idle non-sentinel mobile may wander
/// within its current area.
/// </summary>
public sealed class MobileAIActivity : BaseActivity
{
	private const int WarningIntervalSeconds = 4;
	private const int MaximumWarnings = 3;
	private const int PeaceResetSeconds = 4;
	private const int HealIntervalSeconds = 10;

	private static readonly Direction[] Directions =
	{
		Direction.North,
		Direction.East,
		Direction.South,
		Direction.West,
		Direction.Up,
		Direction.Down,
	};

	private static readonly KillCommand Kill = new();
	private static readonly MoveCommand Move = new();
	private static readonly TextConnection Connection = new(TextReader.Null, TextWriter.Null);

	/// <summary>Runs every second.</summary>
	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;

		foreach (var mobile in game.MobileInstances)
		{
			if (!mobile.IsAlive || !mobile.IsInWorld || mobile.IsFighting)
			{
				mobile.ProtectiveState = null;
				continue;
			}

			var handled = false;
			if ((mobile.Definition.Flags & MobileFlags.Healer) != 0)
				handled = RunHealer(game, mobile);

			if (!handled)
			{
				handled = mobile.Definition.AggroType switch
				{
					AggroType.None => ResetNoneAggro(mobile),
					AggroType.Aggro => RunAggro(game, mobile),
					AggroType.Protective => RunProtective(game, mobile),
					_ => false,
				};
			}

			if (!handled)
				TryWander(game, mobile);
		}
	}

	private static bool RunHealer(Game game, MobileInstance mobile)
	{
		var wasCoolingDown = mobile.HealCooldownSeconds > 0;
		if (wasCoolingDown)
			mobile.HealCooldownSeconds--;

		if (mobile.CurrentRoom is not { } room)
			return false;

		var target = game.GetRoomPlayers(room)
			.FirstOrDefault(player => player.IsAlive && player.CurrentHitpoints < player.MaxHitpoints);
		if (target is null)
			return false;

		if (!wasCoolingDown)
		{
			// First sight of a wounded player: wait one full interval before healing.
			mobile.HealCooldownSeconds = HealIntervalSeconds;
			return true;
		}

		if (mobile.HealCooldownSeconds > 0)
			return true;

		if (!game.TryGetAbility("cureLightWounds", out var ability)
			|| !mobile.Definition.Abilities.ContainsKey(ability))
		{
			return false;
		}

		var context = new CommandContext(mobile, "cast", target.Name, Connection, _ => { });
		if (!context.CastSpell(ability, target))
			return false;

		mobile.HealCooldownSeconds = HealIntervalSeconds;
		return true;
	}

	private static bool ResetNoneAggro(MobileInstance mobile)
	{
		mobile.ProtectiveState = null;
		return false;
	}

	private static bool RunAggro(Game game, MobileInstance mobile)
	{
		mobile.ProtectiveState = null;
		if (mobile.CurrentRoom is not { } room)
			return false;

		foreach (var player in game.GetRoomPlayers(room))
		{
			if (!IsEligible(player))
				continue;

			Attack(game, mobile, player);
			return true;
		}

		return false;
	}

	private static bool IsEligible(Player player) => player.IsAlive && !player.IgnoreAggro;

	private bool RunProtective(Game game, MobileInstance mobile)
	{
		if (mobile.CurrentRoom is not { } room)
		{
			mobile.ProtectiveState = null;
			return false;
		}

		var eligible = game.GetRoomPlayers(room).Where(IsEligible).ToList();
		var fightingPlayer = eligible.FirstOrDefault(player => player.IsFighting);
		if (fightingPlayer is not null)
		{
			mobile.ProtectiveState = null;
			Attack(game, mobile, fightingPlayer);
			return true;
		}

		if (mobile.ProtectiveState is not { } state)
		{
			if (eligible.Count == 0)
				return false;

			state = new ProtectiveState();
			mobile.ProtectiveState = state;
			SelectTarget(game, mobile, state, eligible);
			return true;
		}

		if (eligible.Count == 0)
		{
			state.EmptySeconds++;
			if (state.EmptySeconds >= PeaceResetSeconds)
			{
				mobile.ProtectiveState = null;
				return false;
			}

			return true;
		}

		state.EmptySeconds = 0;
		if (state.Target is null || !eligible.Contains(state.Target))
		{
			SelectTarget(game, mobile, state, eligible);
			return true;
		}

		state.SecondsSinceWarning++;
		if (state.SecondsSinceWarning < WarningIntervalSeconds)
			return true;

		state.SecondsSinceWarning = 0;
		if (state.Warnings < MaximumWarnings)
		{
			state.Warnings++;
			SendWarning(game, mobile, state.Target, state.Warnings);
			return true;
		}

		Attack(game, mobile, state.Target);
		mobile.ProtectiveState = null;
		return true;
	}

	private void SelectTarget(
		Game game,
		MobileInstance mobile,
		ProtectiveState state,
		IReadOnlyList<Player> eligible)
	{
		state.Target = eligible[Random.Shared.Next(eligible.Count)];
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

	private static void Attack(Game game, MobileInstance mobile, Player target)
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
			Connection,
			_ => { });
		Kill.Execute(context);
	}

	private static void TryWander(Game game, MobileInstance mobile)
	{
		if ((mobile.Definition.Flags & MobileFlags.Sentinel) != 0)
			return;

		var chance = game.Settings.NpcWanderChance;
		if (chance <= 0 || !RandomRules.RollPercentage(chance))
			return;

		var room = mobile.CurrentRoom;
		if (room is null)
			return;

		var direction = Directions[Random.Shared.Next(Directions.Length)];
		if (!room.Exits.TryGetValue(direction, out var destination))
			return;

		if (!ReferenceEquals(destination.Area, room.Area))
			return;

		var context = new CommandContext(
			mobile,
			direction.ToString().ToLowerInvariant(),
			string.Empty,
			Connection,
			_ => { });
		Move.Execute(context);
	}
}
