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
			return;

		Session.Log?.WriteInput(input);

		var word = input.ToLowerInvariant();
		var matched = Session.Commands.FirstOrDefault(c => c.Matches(word));
		if (matched is null)
		{
			SendLine(Color("Unknown command. Type 'help' for a list of commands.", Ansi.Red));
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

		var context = CreateContext(word);
		matched.Execute(context);
		Session.CurrentRoom = context.CurrentRoom;
	}

	private CommandContext CreateContext(string command) => new(
		Session.Game,
		Session.Player!,
		Session.CurrentRoom,
		command,
		Session.Connection,
		SendLine);
}
