using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Shows the abilities the player knows and their power: <c>abilities</c>.</summary>
public sealed class AbilitiesCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "abilities" };

	public override string Usage => "abilities";

	public override string Description => "show the abilities you know and their power";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players have abilities.", Ansi.Red));
			return;
		}

		var abilities = player.KnownAbilities
			.OrderBy(entry => entry.Key.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Abilities", Ansi.BoldCyan));

		if (abilities.Count == 0)
		{
			context.WriteLine(context.Color(" You know no abilities.", Ansi.Gray));
			return;
		}

		foreach (var (ability, power) in abilities)
		{
			var line = $" {context.Color(ability.Name, Ansi.BoldYellow)}";
			if ((ability.Flags & AbilityFlags.DependOnPower) != 0)
				line += $" {context.Color($"power {power}", Ansi.Green)}";

			context.WriteLine(line);
		}
	}
}
