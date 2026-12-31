using AbarimMUD.Console.Commands;

namespace AbarimMUD.Console;

/// <summary>
/// Active gameplay: renders the room and dispatches commands. <c>quit</c> either ends the
/// connection or returns to the main menu, depending on how the session was entered.
/// </summary>
public sealed class GameHandler : Handler
{
	private readonly bool _returnToMenu;

	public GameHandler(GameSession session, bool returnToMenu)
		: base(session)
	{
		_returnToMenu = returnToMenu;
	}

	public override void OnSet() => RoomRenderer.Show(CreateContext(string.Empty));

	public override void Process(string input)
	{
		if (input.Length == 0)
		{
			Session.Prompt();
			return;
		}

		Session.Log?.WriteInput(input);

		var spaceIndex = input.IndexOf(' ');
		var word = (spaceIndex < 0 ? input : input[..spaceIndex]).ToLowerInvariant();
		var argument = spaceIndex < 0 ? string.Empty : input[(spaceIndex + 1)..].Trim();

		var role = Session.Player?.Role ?? Model.Role.Player;
		var available = Session.Commands.Where(c => c.IsAvailableTo(role)).ToList();
		var resolution = CommandResolver.Resolve(available, word);

		if (resolution.IsAmbiguous)
		{
			var options = string.Join(", ", resolution.Ambiguous.Select(c => c.Names.First()));
			SendLine(Color($"Which command? '{word}' is ambiguous: {options}.", Ansi.Red));
			Session.Prompt();
			return;
		}

		var matched = resolution.Command;
		if (Session.Player is { } actingPlayer && matched is not AutoHealCommand)
			actingPlayer.InterruptAutoHeal("another action was taken");

		if (matched is null)
		{
			var exactOnly = CommandResolver.ExactOnlyPrefixMatches(available, word);
			if (exactOnly.Count > 0)
			{
				var names = string.Join(", ", exactOnly.Select(c => c.Names.First()));
				SendLine(Color($"Unknown command. Did you mean '{names}'? Type it in full.", Ansi.Red));
			}
			else
			{
				SendLine(Color(CommandResolver.UnknownCommandMessage, Ansi.Red));
			}

			Session.Prompt();
			return;
		}

		if (matched.IsTerminating)
		{
			SendLine(_returnToMenu ? "You return to the main menu." : "Goodbye.");
			Session.EndGameplay();

			if (_returnToMenu && Session.Account is not null)
				Session.CurrentHandler = new MainMenuHandler(Session);
			else
				Session.End();

			return;
		}

		var context = CreateContext(word, argument);
		matched.Execute(context);
	}

	private CommandContext CreateContext(string command, string argument = "") => new(
		Session.Player!,
		command,
		argument,
		Session.Connection,
		SendLine);
}
