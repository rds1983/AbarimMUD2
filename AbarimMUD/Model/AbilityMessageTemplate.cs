namespace AbarimMUD.Model;

/// <summary>
/// Expands ability combat-message templates. Supported tokens (case-insensitive):
/// <list type="bullet">
/// <item><c>{user.Name}</c>, <c>{target.Name}</c> — the creature's name.</item>
/// <item><c>{user.pronoun}</c>, <c>{target.pronoun}</c> — object pronoun: him, her or it.</item>
/// <item><c>{user.possessive}</c>, <c>{target.possessive}</c> — his, her or its.</item>
/// <item><c>{damage}</c> — the damage dealt (0 on a miss).</item>
/// </list>
/// </summary>
public static class AbilityMessageTemplate
{
	public static string Render(string? template, Creature user, Creature target, int damage)
	{
		if (string.IsNullOrEmpty(template))
			return string.Empty;

		ArgumentNullException.ThrowIfNull(user);
		ArgumentNullException.ThrowIfNull(target);

		return template
			.Replace("{user.Name}", user.Name, StringComparison.OrdinalIgnoreCase)
			.Replace("{target.Name}", target.Name, StringComparison.OrdinalIgnoreCase)
			.Replace("{user.pronoun}", Pronoun(user), StringComparison.OrdinalIgnoreCase)
			.Replace("{target.pronoun}", Pronoun(target), StringComparison.OrdinalIgnoreCase)
			.Replace("{user.possessive}", Possessive(user), StringComparison.OrdinalIgnoreCase)
			.Replace("{target.possessive}", Possessive(target), StringComparison.OrdinalIgnoreCase)
			.Replace("{damage}", damage.ToString(), StringComparison.OrdinalIgnoreCase);
	}

	private static Sex? SexOf(Creature creature) => creature switch
	{
		Player player => player.Sex,
		MobileInstance mobile => mobile.Definition.Sex,
		_ => null,
	};

	private static string Pronoun(Creature creature) => SexOf(creature) switch
	{
		Sex.Female => "her",
		Sex.Male => "him",
		_ => "it",
	};

	private static string Possessive(Creature creature) => SexOf(creature) switch
	{
		Sex.Female => "her",
		Sex.Male => "his",
		_ => "its",
	};
}
