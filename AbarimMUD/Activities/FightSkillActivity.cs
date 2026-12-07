using AbarimMUD.Combat;

namespace AbarimMUD.Activities;

/// <summary>
/// Uses each fighting player's chosen fight skill once a second. A fight skill fires only when
/// the player is not on command lag, knows the ability and can pay its costs; using it starts
/// the ability's own command lag, which spaces the next use out.
/// </summary>
public sealed class FightSkillActivity : BaseActivity
{
	public override TimeSpan Period => TimeSpan.FromSeconds(1);

	public override void Run()
	{
		var game = GameContext.Game;

		foreach (var fight in game.Fights.ToList())
		{
			if (fight.IsOver)
				continue;

			FightSkillUser.Use(game, fight);
		}
	}
}
