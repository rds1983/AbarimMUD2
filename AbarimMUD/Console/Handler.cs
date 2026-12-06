namespace AbarimMUD.Console;

/// <summary>
/// A state of a player's session (login, main menu, gameplay...). The session dispatches
/// input to the current handler; handlers switch by assigning
/// <see cref="GameSession.CurrentHandler"/>. Handlers are plain synchronous code.
/// </summary>
public abstract class Handler
{
	protected Handler(GameSession session)
	{
		Session = session ?? throw new ArgumentNullException(nameof(session));
	}

	protected GameSession Session { get; }

	/// <summary>Called when this handler becomes current.</summary>
	public abstract void OnSet();

	/// <summary>Processes one trimmed input line.</summary>
	public abstract void Process(string input);

	protected void Send(string text) => Session.Send(text);

	protected void SendLine(string text = "") => Session.SendLine(text);

	protected string Color(string text, string color) => Session.Color(text, color);
}
