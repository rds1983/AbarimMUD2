using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Casts a known spell: <c>cast &lt;spell&gt; [target]</c>.</summary>
public sealed class CastCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "cast" };

	public override string Usage => "cast '<spell>' [target]";

	public override string Description => "cast a known spell";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can cast spells.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Cast what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var spells = player.KnownAbilities.Keys
			.Where(ability => ability.Type == AbilityType.Spell)
			.ToList();

		if (!TryParseSpell(
			spells,
			argument,
			out var ability,
			out var spellName,
			out var targetName,
			out var ambiguous))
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

		context.CastSpell(ability, targetName);
	}

	internal static bool TryParseSpell(
		IReadOnlyList<Ability> spells,
		string argument,
		out Ability? ability,
		out string spellName,
		out string targetName,
		out IReadOnlyList<Ability> ambiguous)
	{
		ability = null;
		targetName = string.Empty;
		ambiguous = Array.Empty<Ability>();
		spellName = argument;

		if (argument[0] != '\'')
			return false;

		var end = argument.IndexOf('\'', 1);
		if (end < 0)
			return false;

		spellName = argument[1..end].Trim();
		if (spellName.Length == 0)
			return false;

		targetName = argument[(end + 1)..].Trim();
		ResolveSpell(spells, spellName, out ability, out ambiguous);
		return true;
	}

	private static bool ResolveSpell(
		IReadOnlyList<Ability> spells,
		string query,
		out Ability? ability,
		out IReadOnlyList<Ability> ambiguous)
	{
		ability = null;
		ambiguous = Array.Empty<Ability>();

		if (string.IsNullOrWhiteSpace(query))
			return false;

		var exact = spells
			.Where(candidate =>
				string.Equals(candidate.Id, query, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(candidate.Name, query, StringComparison.OrdinalIgnoreCase))
			.ToList();
		var matches = exact.Count > 0
			? exact
			: spells
				.Where(candidate =>
					candidate.Id.StartsWith(query, StringComparison.OrdinalIgnoreCase)
					|| candidate.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
				.ToList();

		if (matches.Count == 0)
			return false;

		if (matches.Count == 1)
		{
			ability = matches[0];
			return true;
		}

		ambiguous = matches;
		return true;
	}
}
