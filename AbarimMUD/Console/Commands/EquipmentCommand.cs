using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Lists every equipment slot, showing the item worn there or <c>(empty)</c> when unused:
/// <c>equipment</c> (or <c>eq</c>).
/// </summary>
public sealed class EquipmentCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "equipment" };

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

		var slots = Enum.GetValues<ItemType>()
			.Where(slot => slot.IsEquipment())
			.ToList();

		foreach (var slot in slots)
		{
			var item = player.Equipment.Get(slot);
			var value = item is null
				? context.Color("(empty)", Ansi.Gray)
				: context.Color(item.Name, Ansi.BoldYellow);

			context.WriteLine($" {context.Color($"{SlotName(slot),-9}", Ansi.Gray)} {value}");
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
