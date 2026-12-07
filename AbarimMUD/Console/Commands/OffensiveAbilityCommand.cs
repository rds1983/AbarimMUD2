using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Base for commands that use an offensive physical ability. With no fight in progress, a
/// target is required and starts the fight; while fighting, the target may be omitted and the
/// actor's current opponent is used. The strike uses the normal hit roll from the attacker's
/// first attack, then deals damage between the ability's power and power + 4, cut by the
/// target's damage reduction.
/// </summary>
public abstract class OffensiveAbilityCommand : BaseCommand
{
	/// <summary>Id of the ability this command invokes.</summary>
	protected abstract string AbilityId { get; }

	public override string Description => $"use the {AbilityId} ability";

	public override string Usage => $"{Names.First()} [target]";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player || !player.IsAlive)
		{
			context.WriteLine(context.Color("Only living players can use abilities.", Ansi.Red));
			return;
		}

		if (!context.Game.TryGetAbility(AbilityId, out var ability)
			|| ability.Type != AbilityType.Physical
			|| (ability.Flags & AbilityFlags.Offensive) == 0)
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return;
		}

		if (!player.KnownAbilities.TryGetValue(ability, out var power))
		{
			context.WriteLine(context.Color("You do not know that ability.", Ansi.Red));
			return;
		}

		var fight = player.ActiveFight;
		Creature target;

		if (fight is not null)
		{
			var opponents = fight.OpponentsOf(player);
			if (context.Argument.Length > 0)
			{
				var candidate = context.FindCreature(context.Argument);
				if (candidate is null || !candidate.IsAlive || !opponents.Contains(candidate))
				{
					context.WriteLine(context.Color("You are not fighting that.", Ansi.Red));
					return;
				}

				target = candidate;
			}
			else
			{
				var opponent = opponents.FirstOrDefault(c => c.IsAlive && c.IsInWorld);
				if (opponent is null)
				{
					context.WriteLine(context.Color("You have no opponent.", Ansi.Red));
					return;
				}

				target = opponent;
			}
		}
		else
		{
			if (context.Argument.Length == 0)
			{
				context.WriteLine(context.Color($"{ability.Name} what? Usage: {Usage}.", Ansi.Red));
				return;
			}

			var candidate = context.FindCreature(context.Argument);
			if (candidate is null)
			{
				context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
				return;
			}

			if (ReferenceEquals(candidate, player))
			{
				context.WriteLine(context.Color("You cannot attack yourself.", Ansi.Red));
				return;
			}

			if (!candidate.IsAlive)
			{
				context.WriteLine(context.Color($"{candidate.Name} is dead already.", Ansi.Red));
				return;
			}

			if (candidate is Player && !context.Game.Settings.EnablePlayerKilling)
			{
				context.WriteLine(context.Color("You cannot attack other players.", Ansi.Red));
				return;
			}

			target = candidate;
		}

		if (player.CurrentMana < ability.ManaCost)
		{
			context.WriteLine(context.Color("You do not have enough mana.", Ansi.Red));
			return;
		}

		if (player.CurrentMoves < ability.MvCost)
		{
			context.WriteLine(context.Color("You are too tired.", Ansi.Red));
			return;
		}

		player.TrySpendMana(ability.ManaCost);
		player.TrySpendMoves(ability.MvCost);

		fight ??= context.Game.StartFight(player, target);

		var attackType = Enum.TryParse<AttackType>(ability.Id, ignoreCase: true, out var parsed)
			? parsed
			: AttackType.Hit;

		var events = new List<FightEvent>();
		fight.RunAbilityStrike(player, target, power, power + 4, attackType, events.Add);

		// Hold the user's next commands for the ability's cooldown; they are queued.
		context.DelayNextCommands(ability.CommandLagInMs);

		if (events.Count > 0)
		{
			var killed = events.Any(e =>
				e.Kind == FightEventKind.Death && ReferenceEquals(e.Defender, target));
			var missed = events.Any(e => e.Kind == FightEventKind.Miss);
			var damage = events.FirstOrDefault(e => e.Kind == FightEventKind.Hit).Damage;

			var (userMessage, roomMessage) = killed
				? (ability.KillToUser, ability.KillToRoom)
				: missed
					? (ability.MissToUser, ability.MissToRoom)
					: (ability.HitToUser, ability.HitToRoom);

			var burials = events.Where(e => e.Kind == FightEventKind.Bury).ToList();

			var userText = RichText.Render(
				AbilityMessageTemplate.Render(userMessage, player, target, damage),
				context.Connection.SupportsColor);
			if (userText.Length > 0)
				context.WriteLine(userText);
			foreach (var burial in burials)
				context.WriteLine(FightRenderer.Render(burial, player, context.Connection.SupportsColor));

			foreach (var creature in context.Game.GetRoomCreatures(context.CurrentRoom))
			{
				if (ReferenceEquals(creature, player))
					continue;
				if (creature is not Player viewer || viewer.Session is not { } session)
					continue;

				var lines = new List<string>();
				var roomText = RichText.Render(
					AbilityMessageTemplate.Render(roomMessage, player, target, damage),
					session.Connection.SupportsColor);
				if (roomText.Length > 0)
					lines.Add(roomText);
				lines.AddRange(burials.Select(burial =>
					FightRenderer.Render(burial, viewer, session.Connection.SupportsColor)));

				if (lines.Count > 0)
					session.SendExternalBatch(lines);
			}
		}

		if (fight.IsOver)
			context.Game.EndFight(fight);
	}
}
