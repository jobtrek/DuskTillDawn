using System.Linq;

namespace DuskTillDawn.Core.Tests;

public class TerminalSessionTests
{
    private const string TurnOnFilter = "sudo systemctl traffic_filter";

    private readonly PlayerProfile _player = new("Bilal");
    private readonly ServerRack _rack = new ServerRoom().Rack;
    private readonly Game _game;
    private readonly TerminalSession _terminal;

    public TerminalSessionTests()
    {
        _game = new Game(_player);
        _terminal = new TerminalSession(_game, _rack, _player);
    }

    [Fact]
    public void Filter_on_a_server_that_is_not_flooded_fails_and_makes_the_player_busy()
    {
        var attack = new SecurityAttack(_rack);
        _game.Launch(attack);
        Server calm = _rack.All.First(server => !attack.Targets.Contains(server));

        TerminalLine line = TurnOnFilterOn(calm);

        Assert.Equal(TerminalTone.Error, line.Tone);
        Assert.True(_terminal.LastFailed);
        Assert.True(_player.IsBusy);
        Assert.Equal(IncidentState.Running, attack.State);
    }

    [Fact]
    public void Filter_on_the_flooded_server_succeeds_and_fixes_the_attack()
    {
        var attack = new SecurityAttack(_rack);
        _game.Launch(attack);

        TerminalLine line = TurnOnFilterOn(attack.Targets.Single());

        Assert.Equal(TerminalTone.Success, line.Tone);
        Assert.False(_terminal.LastFailed);
        Assert.Equal(IncidentState.Succeeded, attack.State);
    }

    [Fact]
    public void Filter_with_nothing_wrong_succeeds_without_a_penalty()
    {
        TerminalLine line = TurnOnFilterOn(_rack.All[0]);

        Assert.Equal(TerminalTone.Success, line.Tone);
        Assert.False(_player.IsBusy);
    }

    private TerminalLine TurnOnFilterOn(Server server)
    {
        _terminal.Run($"ssh {server.Name.ToLowerInvariant()}");
        return Assert.Single(_terminal.Run(TurnOnFilter));
    }
}
