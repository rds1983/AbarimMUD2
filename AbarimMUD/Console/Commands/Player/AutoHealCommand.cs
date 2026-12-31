using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Starts automatic healing with a known healing spell: <c>autoheal '&lt;spell&gt;'</c>.
/// </summary>
public sealed class AutoHealCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "autoheal" };

	public override string Usage => "autoheal '<spell>'";

	public override string Description => "automatically cast a healing spell on yourself while badly wounded";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can auto-heal.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Auto-heal with what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var spells = player.KnownAbilities.Keys
			.Where(ability => ability.Type == AbilityType.Spell)
			.ToList();

		if (!CastCommand.TryParseSpell(
				spells,
				argument,
				out var ability,
				out var spellName,
				out var targetName,
				out var ambiguous)
			|| targetName.Length > 0)
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (ambiguous.Count > 1)
		{
			var names = string.Join(", ", ambiguous.Select(match => match.Name));
			context.WriteLine(context.Color(
				$"Which spell? '{spellName}' matches {names}.",
				Ansi.Red));
			return;
		}

		if (ability is null)
		{
			context.WriteLine(context.Color($"You don't know how to cast '{spellName}'.", Ansi.Red));
			return;
		}

		if (!ability.InstantEffects.Any(effect => effect.Type == InstantEffectType.Heal))
		{
			context.WriteLine(context.Color($"{ability.Name} is not a healing spell.", Ansi.Red));
			return;
		}

		if (!player.NeedsAutoHeal)
		{
			context.WriteLine(context.Color(
				"You are not wounded enough to need auto-heal.",
				Ansi.Red));
			return;
		}

		if (player.CurrentMana < ability.ManaCost)
		{
			context.WriteLine(context.Color(
				$"You don't have enough mana to cast {ability.Name}.",
				Ansi.Red));
			return;
		}

		player.AutoHealSpell = ability;
		context.WriteLine(context.Color($"Auto-heal set to {ability.Name}.", Ansi.Green));
	}
}
