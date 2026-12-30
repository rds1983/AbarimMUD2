using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>How an ability turned out, used to pick the ability's message.</summary>
public enum AbilityOutcome
{
	Miss,
	Hit,
	Kill,
}

/// <summary>
/// Runs abilities. A command only does the checks specific to its ability and supplies how much
/// damage a hit deals; <see cref="UseAbility"/> handles the target, costs, ability checks, the
/// hit roll, damage, deaths and messages. The fight skill runs the same command, so a player's
/// automatic ability behaves exactly like typing it.
/// </summary>
public static class AbilityHelper
{
	/// <summary>Damage of <paramref name="power"/> weapon blows (used by stab-like abilities).</summary>
	public static int WeaponBlows(Player player, Creature target, int power)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(target);

		var attack = player.CreatureStats.Attacks.FirstOrDefault();
		if (attack is null)
			return 0;

		var reduction = target.CreatureStats.DamageReduction;
		var damage = 0;
		for (var i = 0; i < power; i++)
		{
			var baseDamage = Random.Shared.Next(attack.MinimumDamage, attack.MaximumDamage + 1);
			damage += (int)Math.Round(baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);
		}

		return damage;
	}

	/// <summary>True when the player wields a weapon that can stab.</summary>
	public static bool HasStabWeapon(Player player) =>
		player.Equipment.Weapon?.Definition is { } weapon
		&& (weapon.Flags & ItemFlags.Stab) != 0;

	/// <summary>
	/// Finds a stab-capable weapon matching <paramref name="keyword"/> in the player's
	/// equipment or inventory. Sets <paramref name="isWielded"/> when the wielded weapon
	/// matched. Returns <c>null</c> when no such weapon is available.
	/// </summary>
	public static ItemInstance? FindStabWeapon(
		Player player,
		string keyword,
		out bool isWielded)
	{
		ArgumentNullException.ThrowIfNull(player);

		isWielded = false;
		if (string.IsNullOrWhiteSpace(keyword))
			return null;

		var wielded = player.Equipment.Weapon;
		if (wielded is not null
			&& IsStabCapable(wielded)
			&& wielded.MatchesKeyword(keyword))
		{
			isWielded = true;
			return wielded;
		}

		foreach (var entry in player.Inventory.Entries)
		{
			if (IsStabCapable(entry.Item) && entry.Item.MatchesKeyword(keyword))
				return entry.Item;
		}

		return null;
	}

	private static bool IsStabCapable(ItemInstance item) =>
		item.Type == ItemType.EquipmentWeapon
		&& (item.Definition.Flags & ItemFlags.Stab) != 0;

	/// <summary>
	/// The ability with the given id, or <c>null</c> when the player does not know it.
	/// </summary>
	public static Ability? EnsurePhysical(this CommandContext context, string name)
	{
		if (!context.Game.TryGetAbility(name, out var ability)
			|| ability.Type != AbilityType.Physical
			|| context.Actor is not Player player
			|| !player.KnownAbilities.ContainsKey(ability))
		{
			context.WriteLine(context.Color($"You don't know how to {name}.", Ansi.Red));
			return null;
		}

		return ability;
	}

	/// <summary>
	/// Applies <paramref name="abilityPower"/>'s affects to the actor without checks (used by
	/// items such as potions that invoke an ability on their user).
	/// </summary>
	public static void UseAbilityNoChecks(this CommandContext context, AbilityPower abilityPower)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(abilityPower);

		if (abilityPower.Ability is null || string.IsNullOrWhiteSpace(abilityPower.Ability.Id))
			throw new ArgumentException("Ability power must reference an ability.", nameof(abilityPower));

		if (abilityPower.Ability.Affects is not null)
			context.Actor.AddTemporaryAffect(abilityPower);
	}

	/// <summary>
	/// Runs a special ability on the player, spending its costs and applying its messages and
	/// special effect. Special abilities do not need to be learned. Returns false when the
	/// ability could not be used.
	/// </summary>
	public static bool UseSpecialAbility(this CommandContext context, Ability ability)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(ability);

		if (context.Actor is not Player player || !player.IsAlive)
		{
			context.WriteLine(context.Color("Only living players can use abilities.", Ansi.Red));
			return false;
		}

		if (ability.IsPrime && !ReferenceEquals(ability.Class, player.Class))
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return false;
		}

		if (ability.Special is not { } special)
		{
			context.WriteLine(context.Color("That ability has no special effect.", Ansi.Red));
			return false;
		}

		if (!CheckCosts(context, player, ability))
			return false;

		player.TrySpendMana(ability.ManaCost);
		player.TrySpendMoves(ability.MvCost);

		switch (special)
		{
			case SpecialAbility.Recall:
				UseRecall(context, player, ability);
				break;
		}

		if (ability.CommandLagInMs > 0)
			context.DelayNextCommands(ability.CommandLagInMs);

		return true;
	}

	private static void UseRecall(CommandContext context, Player player, Ability ability)
	{
		var from = context.CurrentRoom;
		SendMessages(context, player, ability, player, AbilityOutcome.Hit, 0);

		context.CurrentRoom = context.Game.GetStartingRoom();

		if (!ReferenceEquals(from, context.CurrentRoom))
		{
			SendRoomMessage(
				context,
				context.CurrentRoom,
				player,
				ability.ArrivalToRoom,
				player,
				player,
				0);
		}

		RoomRenderer.Show(context);
	}

	/// <summary>
	/// Casts <paramref name="ability"/> on <paramref name="targetName"/> (or the caster when the
	/// spell is not offensive and no target is given), spending its costs and applying its
	/// affects and instant effects. Returns false when the spell could not be cast.
	/// </summary>
	public static bool CastSpell(this CommandContext context, Ability ability, string targetName)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(ability);

		if (!TryPrepareSpell(context, ability, out var caster, out var power))
			return false;

		if (!TryResolveSpellTarget(context, caster, ability, targetName, out var target))
			return false;

		return ExecuteSpell(context, caster, ability, power, target);
	}

	/// <summary>
	/// Casts <paramref name="ability"/> on <paramref name="target"/>, spending its costs and
	/// applying its affects and instant effects. Returns false when the spell could not be cast.
	/// </summary>
	public static bool CastSpell(this CommandContext context, Ability ability, Creature target)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(ability);
		ArgumentNullException.ThrowIfNull(target);

		if (!TryPrepareSpell(context, ability, out var caster, out var power))
			return false;

		if (!target.IsAlive)
		{
			context.WriteLine(context.Color($"{target.Name} is dead already.", Ansi.Red));
			return false;
		}

		return ExecuteSpell(context, caster, ability, power, target);
	}

	private static bool TryPrepareSpell(
		CommandContext context,
		Ability ability,
		out Creature caster,
		out int power)
	{
		caster = context.Actor;
		power = 0;

		if (!caster.IsAlive)
		{
			context.WriteLine(context.Color("Only living creatures can use abilities.", Ansi.Red));
			return false;
		}

		if (ability.Type != AbilityType.Spell)
		{
			context.WriteLine(context.Color($"{ability.Name} is not a spell.", Ansi.Red));
			return false;
		}

		if (!TryGetAbilityPower(caster, ability, out power))
		{
			context.WriteLine(context.Color($"You don't know how to cast '{ability.Name}'.", Ansi.Red));
			return false;
		}

		if (ability.IsPrime
			&& caster is Player player
			&& !ReferenceEquals(ability.Class, player.Class))
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return false;
		}

		return true;
	}

	private static bool TryGetAbilityPower(Creature caster, Ability ability, out int power)
	{
		power = 0;
		return caster switch
		{
			Player player => player.KnownAbilities.TryGetValue(ability, out power),
			MobileInstance mobile => mobile.Definition.Abilities.TryGetValue(ability, out power),
			_ => false,
		};
	}

	private static bool ExecuteSpell(
		CommandContext context,
		Creature caster,
		Ability ability,
		int power,
		Creature target)
	{
		if (!CheckCosts(context, caster, ability))
			return false;

		caster.TrySpendMana(ability.ManaCost);
		caster.TrySpendMoves(ability.MvCost);

		context.WriteLine(BuildCasterCastLine(context, caster, ability, target));

		Fight? fight = null;
		if ((ability.Flags & AbilityFlags.Offensive) != 0)
			fight = caster.ActiveFight ?? context.Game.StartFight(caster, target);

		if (ability.Affects is not null)
			target.AddTemporaryAffect(new AbilityPower(ability, power));

		var damage = 0;
		foreach (var effect in ability.InstantEffects)
		{
			var rolled = Random.Shared.Next(effect.Power.Min, effect.Power.Max + 1);
			switch (effect.Type)
			{
				case InstantEffectType.Heal:
					target.Heal(ScaleByPercent(rolled, caster.CreatureStats.HealBonus));
					break;

				case InstantEffectType.HolyDamage:
					damage += ScaleByPercent(rolled, caster.CreatureStats.SpellBonus);
					break;
			}
		}

		var events = new List<FightEvent>();
		var killed = false;
		if (damage > 0)
		{
			target.TakeDamage(damage);
			if (!target.IsAlive)
			{
				killed = true;
				DeathHandler.Process(target, caster, events.Add);
			}
		}

		var isOffensive = (ability.Flags & AbilityFlags.Offensive) != 0;
		if (isOffensive)
		{
			SendMessages(
				context,
				caster,
				ability,
				target,
				killed ? AbilityOutcome.Kill : AbilityOutcome.Hit,
				damage,
				events,
				BuildRoomCastLine(caster, ability, target, isOffensive));
		}
		else
		{
			SendBeneficialSpellMessages(context, caster, ability, target);
		}

		if (fight?.IsOver == true)
			context.Game.EndFight(fight);

		if (ability.CommandLagInMs > 0)
			context.DelayNextCommands(ability.CommandLagInMs);

		return true;
	}

	private static bool TryResolveSpellTarget(
		CommandContext context,
		Creature caster,
		Ability ability,
		string targetName,
		out Creature target)
	{
		if ((ability.Flags & AbilityFlags.Offensive) != 0)
			return TryResolveTarget(context, caster, ability, targetName, out target);

		if (targetName.Length == 0)
		{
			target = caster;
			return true;
		}

		var candidate = context.FindCreature(targetName);
		if (candidate is null)
		{
			context.WriteLine(context.Color($"There is no '{targetName}' here.", Ansi.Red));
			target = null!;
			return false;
		}

		if (!candidate.IsAlive)
		{
			context.WriteLine(context.Color($"{candidate.Name} is dead already.", Ansi.Red));
			target = null!;
			return false;
		}

		target = candidate;
		return true;
	}

	private static int ScaleByPercent(int value, int percent) =>
		(int)Math.Round(value * (100 + percent) / 100.0, MidpointRounding.ToEven);

	/// <summary>
	/// Uses <paramref name="ability"/> on a target and reports the result. Returns false when the
	/// ability could not be used. <paramref name="checks"/> gives the success chance of each
	/// attempt (one attempt by default); <paramref name="damageRoller"/> says how much a hit deals.
	/// </summary>
	public static bool UseAbility(
		this CommandContext context,
		Ability ability,
		string targetName,
		Func<Player, Creature, int, int> damageRoller,
		int[]? checks = null)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(ability);

		if (!TryPrepareAbility(
			context,
			ability,
			targetName,
			out var player,
			out var target,
			out var power))
		{
			return false;
		}

		var fight = player.ActiveFight ?? context.Game.StartFight(player, target);
		var attack = player.CreatureStats.Attacks.FirstOrDefault();

		foreach (var chance in checks ?? new[] { 100 })
		{
			if (!player.IsAlive || !target.IsAlive)
				break;

			player.TrySpendMana(ability.ManaCost);
			player.TrySpendMoves(ability.MvCost);

			if (!RandomRules.RollPercentage(chance)
				|| attack is null
				|| !Fight.RollsHit(attack, target.CreatureStats.ArmorClass))
			{
				SendMessages(context, player, ability, target, AbilityOutcome.Miss, 0);
				continue;
			}

			var damage = damageRoller(player, target, power);
			target.TakeDamage(damage);
			var killed = !target.IsAlive;

			if (!killed)
			{
				SendMessages(context, player, ability, target, AbilityOutcome.Hit, damage);
				continue;
			}

			var events = new List<FightEvent>();
			DeathHandler.Process(target, player, events.Add);
			SendMessages(context, player, ability, target, AbilityOutcome.Kill, damage, events);
		}

		if (fight.IsOver)
			context.Game.EndFight(fight);

		if (ability.CommandLagInMs > 0)
			context.DelayNextCommands(ability.CommandLagInMs);

		return true;
	}

	/// <summary>
	/// Checks whether <paramref name="ability"/> can be used on the named target without
	/// starting the attack. Reports any failure to the actor. Used before temporarily
	/// changing equipment so invalid targets leave state untouched.
	/// </summary>
	public static bool CanUseAbility(
		this CommandContext context,
		Ability ability,
		string targetName)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(ability);

		return TryPrepareAbility(
			context,
			ability,
			targetName,
			out _,
			out _,
			out _);
	}

	private static bool TryPrepareAbility(
		CommandContext context,
		Ability ability,
		string targetName,
		out Player player,
		out Creature target,
		out int power)
	{
		player = null!;
		target = null!;
		power = 0;

		if (context.Actor is not Player actor || !actor.IsAlive)
		{
			context.WriteLine(context.Color("Only living players can use abilities.", Ansi.Red));
			return false;
		}

		if (!actor.KnownAbilities.TryGetValue(ability, out var knownPower))
		{
			context.WriteLine(context.Color("You don't know that ability.", Ansi.Red));
			return false;
		}

		// A prime ability belongs to one class only.
		if (ability.IsPrime && !ReferenceEquals(ability.Class, actor.Class))
		{
			context.WriteLine(context.Color("You cannot use that ability.", Ansi.Red));
			return false;
		}

		if (!TryResolveTarget(context, actor, ability, targetName, out var resolvedTarget))
			return false;

		if (!CheckTarget(context, actor, ability, resolvedTarget))
			return false;

		player = actor;
		target = resolvedTarget;
		power = knownPower;
		return true;
	}

	private static bool TryResolveTarget(
		CommandContext context,
		Creature player,
		Ability ability,
		string targetName,
		out Creature target)
	{
		if (targetName.Length == 0)
		{
			var opponent = player.ActiveFight is { } fight
				? fight.OpponentsOf(player).FirstOrDefault(c => c.IsAlive && c.IsInWorld)
				: null;

			if (opponent is null)
			{
				context.WriteLine(context.Color($"{ability.Name} who?", Ansi.Red));
				target = null!;
				return false;
			}

			target = opponent;
			return true;
		}

		var candidate = context.FindCreature(targetName);
		if (candidate is null)
		{
			context.WriteLine(context.Color($"There is no '{targetName}' here.", Ansi.Red));
			target = null!;
			return false;
		}

		if (ReferenceEquals(candidate, player))
		{
			context.WriteLine(context.Color("You cannot attack yourself.", Ansi.Red));
			target = null!;
			return false;
		}

		if (!candidate.IsAlive)
		{
			context.WriteLine(context.Color($"{candidate.Name} is dead already.", Ansi.Red));
			target = null!;
			return false;
		}

		if (player is Player && candidate is Player && !context.Game.Settings.EnablePlayerKilling)
		{
			context.WriteLine(context.Color("You cannot attack other players.", Ansi.Red));
			target = null!;
			return false;
		}

		target = candidate;
		return true;
	}

	private static bool CheckTarget(
		CommandContext context,
		Player player,
		Ability ability,
		Creature target)
	{
		if ((ability.Flags & AbilityFlags.TargetFullHp) != 0
			&& target.CurrentHitpoints < target.MaxHitpoints)
		{
			context.WriteLine(context.Color(
				$"{target.Name} is already hurt and wary; {ability.Name} needs a fresh, unwounded target.",
				Ansi.Red));
			return false;
		}

		if ((ability.Flags & AbilityFlags.NotFighting) != 0 && target.IsFighting)
		{
			context.WriteLine(context.Color($"{target.Name} is already fighting.", Ansi.Red));
			return false;
		}

		return CheckCosts(context, player, ability);
	}

	private static bool CheckCosts(CommandContext context, Creature player, Ability ability)
	{
		if (player.CurrentMoves < ability.MvCost)
		{
			context.WriteLine(context.Color("Not enough moves.", Ansi.Red));
			return false;
		}

		if (player.CurrentMana < ability.ManaCost)
		{
			context.WriteLine(context.Color("Not enough mana.", Ansi.Red));
			return false;
		}

		return true;
	}

	private static void SendRoomMessage(
		CommandContext context,
		Room room,
		Creature except,
		string? template,
		Player player,
		Creature target,
		int damage)
	{
		if (string.IsNullOrWhiteSpace(template))
			return;

		foreach (var viewer in context.Game.GetRoomCreatures(room).OfType<Player>())
		{
			if (ReferenceEquals(viewer, except) || viewer.Session is not { } session)
				continue;

			var text = RichText.Render(
				AbilityMessageTemplate.Render(template, player, target, damage),
				session.Connection.SupportsColor);
			if (text.Length > 0)
				session.SendExternal(text);
		}
	}

	private static string BuildCasterCastLine(
		CommandContext context,
		Creature caster,
		Ability ability,
		Creature target)
	{
		var spell = ability.Name.ToLowerInvariant();
		return context.Color("You utter the words, ", Ansi.Gray)
			+ context.Color($"\"{spell}\"", Ansi.BoldYellow)
			+ context.Color(".", Ansi.Gray);
	}

	private static string BuildRoomCastLine(
		Creature caster,
		Ability ability,
		Creature target,
		bool offensive,
		bool targetAsYou = false)
	{
		var spell = ability.Name.ToLowerInvariant();
		return
			$"[boldcyan]{caster.Name}[/boldcyan] [white]utters the words, [/white]" +
			$"[boldyellow]\"{spell}\"[/boldyellow][white].[/white]";
	}

	private static void SendBeneficialSpellMessages(
		CommandContext context,
		Creature caster,
		Ability ability,
		Creature target)
	{
		if (ReferenceEquals(target, caster) && caster is Player)
		{
			var text = RichText.Render(
				AbilityMessageTemplate.Render(ability.HitToUser, caster, target, 0),
				context.Connection.SupportsColor);
			if (text.Length > 0)
				context.WriteLine(text);
		}

		if (caster.CurrentRoom is not { } room)
			return;

		foreach (var viewer in context.Game.GetRoomPlayers(room))
		{
			if (ReferenceEquals(viewer, caster) || viewer.Session is not { } session)
				continue;

			var isTarget = ReferenceEquals(viewer, target);
			var castLine = RichText.Render(
				BuildRoomCastLine(caster, ability, target, offensive: false, targetAsYou: isTarget),
				session.Connection.SupportsColor);
			var lines = new List<string> { castLine };
			var template = isTarget ? ability.HitToUser : ability.HitToRoom;
			if (!string.IsNullOrWhiteSpace(template))
			{
				var text = RichText.Render(
					AbilityMessageTemplate.Render(template, caster, target, 0),
					session.Connection.SupportsColor);
				if (text.Length > 0)
					lines.Add(text);
			}

			session.SendExternalBatch(lines);
		}
	}

	private static void SendMessages(
		CommandContext context,
		Creature player,
		Ability ability,
		Creature target,
		AbilityOutcome outcome,
		int damage,
		IReadOnlyList<FightEvent>? events = null,
		string? roomPrefix = null)
	{
		var (userMessage, roomMessage) = outcome switch
		{
			AbilityOutcome.Kill => (ability.KillToUser, ability.KillToRoom),
			AbilityOutcome.Miss => (ability.MissToUser, ability.MissToRoom),
			_ => (ability.HitToUser, ability.HitToRoom),
		};

		var allEvents = events ?? Array.Empty<FightEvent>();
		var burials = allEvents
			.Where(e => e.Kind == FightEventKind.Bury)
			.ToList();
		var feedback = allEvents
			.Where(e => e.Kind is FightEventKind.Bury
				or FightEventKind.Experience
				or FightEventKind.LevelUp
				or FightEventKind.Gold
				or FightEventKind.Loot)
			.ToList();

		var userText = RichText.Render(
			AbilityMessageTemplate.Render(userMessage, player, target, damage),
			context.Connection.SupportsColor);
		if (userText.Length > 0)
			context.WriteLine(userText);
		foreach (var followUp in feedback)
		{
			var line = FightRenderer.Render(followUp, player, context.Connection.SupportsColor);
			if (line.Length > 0)
				context.WriteLine(line);
		}

		if (player.CurrentRoom is not { } room)
			return;

		foreach (var viewer in context.Game.GetRoomCreatures(room).OfType<Player>())
		{
			if (ReferenceEquals(viewer, player) || viewer.Session is not { } session)
				continue;

			var lines = new List<string>();
			if (!string.IsNullOrWhiteSpace(roomPrefix))
				lines.Add(RichText.Render(roomPrefix, session.Connection.SupportsColor));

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
}
