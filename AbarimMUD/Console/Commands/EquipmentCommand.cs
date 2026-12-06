using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Lists everything the player is wearing and wielding, one line per occupied slot:
/// <c>equipment</c> (or <c>eq</c>).
/// </summary>
public sealed class EquipmentCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "equipment", "eq" };

	public override string Usage => "equipment (eq)";

	public override string Description => "show what you are wearing and wielding";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players wear equipment.", Ansi.Red));
			return;
		}

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Equipment", Ansi.BoldCyan));

		var slots = player.Equipment.Slots
			.OrderBy(s => s.Key)
			.ToList();
		if (slots.Count == 0)
		{
			context.WriteLine(context.Color(" You are wearing nothing.", Ansi.Gray));
		}
		else
		{
			foreach (var (slot, item) in slots)
			{
				context.WriteLine(
					$" {context.Color($"{SlotName(slot),-9}", Ansi.Gray)} {context.Color(item.Name, Ansi.BoldYellow)}");
			}
		}

		context.WriteLine(string.Empty);
	}

	/// <summary>The display name for a slot, for example <c>EquipmentHead</c> becomes <c>head</c>.</summary>
	private static string SlotName(ItemType slot)
	{
		var name = slot.ToString();
		const string prefix = "Equipment";
		return name.StartsWith(prefix, StringComparison.Ordinal)
			? name[prefix.Length..].ToLowerInvariant()
			: name.ToLowerInvariant();
	}
}
