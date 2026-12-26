using System.Globalization;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Spawns a mobile in the caller's current room: <c>spawn mobile grayWolf</c> for a global
/// mobile, or <c>spawn mobile 4</c> for an area mobile of the current area. Builders and
/// above may use it.
/// </summary>
public sealed class SpawnCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "spawn" };

	public override string Usage => "spawn mobile <mobileId>";

	public override string Description => "spawn a mobile in your current room";

	public override Role MinRole => Role.Builder;

	protected override void InternalExecute(CommandContext context)
	{
		if (context.CurrentRoom is not { } room)
		{
			context.WriteLine(context.Color("You are not in a room.", Ansi.Red));
			return;
		}

		var parts = context.Argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 2 || !string.Equals(parts[0], "mobile", StringComparison.OrdinalIgnoreCase))
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		var mobileText = parts[1];
		IMobile definition;

		if (int.TryParse(mobileText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var areaMobileId))
		{
			var area = context.Game.World.Areas.FirstOrDefault(area => area.Rooms.Contains(room));
			var areaMobile = area?.Mobiles.FirstOrDefault(mobile => mobile.Id == areaMobileId);
			if (areaMobile is null)
			{
				context.WriteLine(context.Color(
					$"There is no area mobile with id {areaMobileId} in this area.",
					Ansi.Red));
				return;
			}

			definition = areaMobile;
		}
		else if (!context.Game.TryGetMobile(mobileText, out var mobile))
		{
			context.WriteLine(context.Color($"There is no mobile called '{mobileText}'.", Ansi.Red));
			return;
		}
		else
		{
			definition = mobile;
		}

		var instance = context.Game.SpawnMobile(definition, room);
		context.WriteLine(context.Color($"You spawn {instance.Name} here.", Ansi.Gray));
	}
}
