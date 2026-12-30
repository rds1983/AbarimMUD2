using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Shows all simple player settings (<c>options</c>), explains one
/// (<c>options &lt;setting&gt;</c>), or changes it (<c>options &lt;setting&gt; &lt;value&gt;</c>).
/// </summary>
public sealed class OptionsCommand : BaseCommand
{
	private static readonly PlayerSetting[] Settings =
	{
		new FightSkillSetting(),
		new StabWeaponSetting(),
		new IgnoreAggroSetting(),
	};

	public override IReadOnlyCollection<string> Names { get; } = new[] { "options" };

	public override string Usage => "options [setting] [value]";

	public override string Description => "show or change your settings";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can change settings.", Ansi.Red));
			return;
		}

		var availableSettings = Settings
			.Where(setting => setting.MinRole <= player.Role)
			.ToList();

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			ShowAllSettings(context, player, availableSettings);
			return;
		}

		var separator = argument.IndexOfAny(new[] { ' ', '\t' });
		var settingName = separator < 0 ? argument : argument[..separator].Trim();
		var value = separator < 0 ? string.Empty : argument[(separator + 1)..].Trim();

		var matches = availableSettings
			.Where(setting => setting.Name.StartsWith(settingName, StringComparison.OrdinalIgnoreCase))
			.ToList();
		if (matches.Count > 1)
		{
			var names = string.Join(", ", matches.Select(setting => setting.Name));
			context.WriteLine(context.Color(
				$"Which setting? '{settingName}' matches {names}.", Ansi.Red));
			return;
		}

		var chosen = matches.FirstOrDefault();
		if (chosen is null)
		{
			context.WriteLine(context.Color($"There is no setting called '{settingName}'.", Ansi.Red));
			return;
		}

		if (value.Length == 0)
			ShowSetting(context, player, chosen);
		else
			chosen.Set(context, player, value);
	}

	private static void ShowAllSettings(
		CommandContext context,
		Player player,
		IReadOnlyList<PlayerSetting> settings)
	{
		context.WriteLine(context.Color("Player settings", Ansi.BoldCyan));
		foreach (var setting in settings)
		{
			context.WriteLine(
				$" {context.Color($"{setting.Name,-11}", Ansi.BoldYellow)}" +
				$" {setting.GetValue(player)}" +
				$" {context.Color($"- {setting.Description}", Ansi.Gray)}");
		}

		context.WriteLine(context.Color(
			"Use 'options <setting>' for details or 'options <setting> <value>' to change one.",
			Ansi.Gray));
	}

	private static void ShowSetting(CommandContext context, Player player, PlayerSetting setting)
	{
		context.WriteLine(context.Color(setting.Name, Ansi.BoldCyan));
		context.WriteLine($" {setting.Description}");
		context.WriteLine($" Current: {context.Color(setting.GetValue(player), Ansi.BoldYellow)}");
		context.WriteLine($" Set with: {setting.Usage}");
	}
}
