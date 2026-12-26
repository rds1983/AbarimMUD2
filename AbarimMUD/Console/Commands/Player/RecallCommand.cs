using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Teleports the player instantly to the game's starting room at the cost of
/// <see cref="ManaCost"/> mana: <c>recall</c>. Refused when the player cannot pay.
/// </summary>
public sealed class RecallCommand : BaseCommand
{
	/// <summary>Mana spent by a successful recall.</summary>
	public const int ManaCost = 35;

	public override IReadOnlyCollection<string> Names { get; } = new[] { "recall" };

	public override string Usage => "recall";

	public override string Description => $"return to where your journey began ({ManaCost} mana)";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("A mere beast has no homeland to be recalled to.", Ansi.Red));
			return;
		}

		var from = context.CurrentRoom;
		var to = context.Game.GetStartingRoom();

		if (from is null)
			return;

		if (ReferenceEquals(from, to))
		{
			context.WriteLine(context.Color("You already stand where your journey began.", Ansi.Gray));
			RoomRenderer.Show(context);
			return;
		}

		if (!player.TrySpendMana(ManaCost))
		{
			context.WriteLine(context.Color(
				$"Your power is too spent to be recalled: it costs {ManaCost} mana, and you have but {player.CurrentMana}.",
				Ansi.Red));
			return;
		}

		context.TellRoom(from, $"{player.Name} vanishes in a swirl of mist.", player);
		context.CurrentRoom = to;
		context.TellRoom(to, $"{player.Name} steps forth from a swirl of mist.", player);

		context.WriteLine(context.Color(
			"The world blurs, and unseen hands draw you back to where your journey began.",
			Ansi.Gray));
		RoomRenderer.Show(context);
	}
}
