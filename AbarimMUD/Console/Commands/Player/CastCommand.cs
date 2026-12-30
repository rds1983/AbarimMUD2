using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Casts a known spell: <c>cast &lt;spell&gt; [target]</c>.</summary>
public sealed class CastCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "cast" };

	public override string Usage => "cast <spell> [target]";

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

		if (!TryParseSpell(spells, argument, out var ability, out var spellName, out var targetName))
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (ability is null)
		{
			context.WriteLine(context.Color($"You don't know how to cast '{spellName}'.", Ansi.Red));
			return;
		}

		context.CastSpell(ability, targetName);
	}

	private static bool TryParseSpell(
		IReadOnlyList<Ability> spells,
		string argument,
		out Ability? ability,
		out string spellName,
		out string targetName)
	{
		ability = null;
		targetName = string.Empty;

		if (argument[0] is '\'' or '"')
		{
			var quote = argument[0];
			var end = argument.IndexOf(quote, 1);
			if (end < 0)
			{
				spellName = argument;
				return false;
			}

			var quotedName = argument[1..end].Trim();
			spellName = quotedName;
			targetName = argument[(end + 1)..].Trim();
			ability = spells.FirstOrDefault(candidate =>
				string.Equals(candidate.Id, quotedName, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(candidate.Name, quotedName, StringComparison.OrdinalIgnoreCase));
			return true;
		}

		var match = spells
			.SelectMany(candidate => new[] { candidate.Id, candidate.Name }
				.Where(key => !string.IsNullOrWhiteSpace(key))
				.Select(key => (Ability: candidate, Key: key)))
			.Where(entry =>
				string.Equals(argument, entry.Key, StringComparison.OrdinalIgnoreCase)
				|| argument.StartsWith(entry.Key + " ", StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(entry => entry.Key.Length)
			.FirstOrDefault();

		if (match.Ability is null)
		{
			spellName = argument;
			return true;
		}

		ability = match.Ability;
		spellName = match.Key;
		targetName = argument[match.Key.Length..].Trim();
		return true;
	}
}
