using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class OptionsCommandTests
{
	private static Player CreatePlayer(Role role = Role.Player) => new()
	{
		Name = "Hero",
		Account = new Account { Name = "acct" },
		Role = role,
		FightSkill = new Ability { Id = "kick", Name = "Kick" },
		StabWeapon = "dagger",
	};

	private static (CommandContext Context, List<string> Output) CreateContext(
		Creature actor,
		string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			actor,
			"options",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		return (context, output);
	}

	[Fact]
	public void OptionsCommand_MatchesOptionsName()
	{
		var command = new OptionsCommand();

		Assert.True(command.Matches("options"));
		Assert.False(command.Matches("config"));
	}

	[Fact]
	public void OptionsCommand_ShowsAllSettings()
	{
		var player = CreatePlayer();
		var (context, output) = CreateContext(player, string.Empty);

		new OptionsCommand().Execute(context);

		Assert.NotEmpty(output);
		Assert.Equal("Kick", player.FightSkill!.Name);
		Assert.Equal("dagger", player.StabWeapon);
	}

	[Fact]
	public void OptionsCommand_ShowsSettingDetails()
	{
		var player = CreatePlayer();
		var (context, output) = CreateContext(player, "fightskill");

		new OptionsCommand().Execute(context);

		Assert.NotEmpty(output);
		Assert.Equal("Kick", player.FightSkill!.Name);
		Assert.Equal("dagger", player.StabWeapon);
	}

	[Fact]
	public void OptionsCommand_RejectsUnknownSetting()
	{
		var player = CreatePlayer();
		var (context, output) = CreateContext(player, "dance");

		new OptionsCommand().Execute(context);

		Assert.NotEmpty(output);
		Assert.Equal("Kick", player.FightSkill!.Name);
		Assert.Equal("dagger", player.StabWeapon);
	}

	[Fact]
	public void OptionsCommand_IgnoreAggro_IsAvailableToBuildersAndHigher()
	{
		var regular = CreatePlayer();
		new OptionsCommand().Execute(CreateContext(regular, "ignoreAggro on").Context);
		Assert.False(regular.IgnoreAggro);

		var builder = CreatePlayer(Role.Builder);
		new OptionsCommand().Execute(CreateContext(builder, "ignoreAggro on").Context);
		Assert.True(builder.IgnoreAggro);

		new OptionsCommand().Execute(CreateContext(builder, "ignoreAggro off").Context);
		Assert.False(builder.IgnoreAggro);

		new OptionsCommand().Execute(CreateContext(builder, "ignoreAggro maybe").Context);
		Assert.False(builder.IgnoreAggro);
	}

	[Fact]
	public void OptionsCommand_IgnoreAggro_IsHiddenFromPlayers()
	{
		var regular = CreatePlayer();
		var builder = CreatePlayer(Role.Builder);
		var (regularContext, regularOutput) = CreateContext(regular, string.Empty);
		var (builderContext, builderOutput) = CreateContext(builder, string.Empty);

		new OptionsCommand().Execute(regularContext);
		new OptionsCommand().Execute(builderContext);

		Assert.True(builderOutput.Count > regularOutput.Count);
	}

	[Fact]
	public void OptionsCommand_RejectsNonPlayer()
	{
		var mobile = new MobileInstance(
			new Mobile
			{
				Id = "wolf",
				ShortName = "a wolf",
				Description = "A wolf.",
				Keywords = { "wolf" },
				Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 1 } },
			},
			new Room { Id = 1, Name = "Room", Description = "A room." });
		var (context, output) = CreateContext(mobile, string.Empty);

		new OptionsCommand().Execute(context);

		Assert.NotEmpty(output);
	}
}
