using AbarimMUD.Console;
using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Delivers fight events to everyone who should see them — the two fighters and any other
/// player in the room — rendered from each recipient's own point of view. A whole batch of
/// output is followed by one prompt, and a blank line separates rounds.
/// </summary>
public static class FightNotifier
{
	/// <summary>
	/// Delivers events to every fighter and onlooker. When <paramref name="suppressPromptFor"/>
	/// is given (the session that ran the triggering command), that session is not prompted
	/// here because the game loop prompts it after the command.
	/// </summary>
	public static void Deliver(Fight fight, IReadOnlyList<FightEvent> events, GameSession? suppressPromptFor = null)
	{
		ArgumentNullException.ThrowIfNull(fight);
		ArgumentNullException.ThrowIfNull(events);

		var game = GameContext.Game;
		var room = fight.Members
			.Select(member => member.CurrentRoom)
			.FirstOrDefault(current => current is not null);

		var recipients = new List<Creature>(fight.Members);
		if (room is not null)
		{
			foreach (var creature in game.GetRoomCreatures(room))
			{
				if (creature is Player && !recipients.Contains(creature))
					recipients.Add(creature);
			}
		}

		foreach (var recipient in recipients)
		{
			if (recipient is not Player { Session: { } session })
				continue;

			var lines = events
				.Select(e => FightRenderer.Render(e, recipient, session.Connection.SupportsColor))
				.ToList();

			// A blank line separates this round's messages from the prompt that follows.
			if (lines.Count > 0)
				lines.Add(string.Empty);

			session.SendExternalBatch(lines, prompt: !ReferenceEquals(session, suppressPromptFor));
		}
	}
}
