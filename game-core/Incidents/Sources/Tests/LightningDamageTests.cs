using System;
using System.Linq;

namespace DuskTillDawn.Core.Tests;

public class LightningDamageTests
{
    private const int Seed = 42;
    private const double AlwaysHits = 1;
    private const double NeverHits = 0;

    [Fact]
    public void A_damaged_panel_is_on_the_roof()
    {
        var panel = new DamagedSolarPanel();

        Assert.Equal(Room.Roof, panel.Room);
    }

    [Fact]
    public void Only_repairing_the_panel_fixes_it()
    {
        foreach (var action in Enum.GetValues<PlayerAction>())
        {
            var panel = new DamagedSolarPanel();
            panel.Start();
            MakeReady(panel);

            panel.Repair(new PlayerProfile("Bilal"), action);

            var expected = action == PlayerAction.RepairPanel ? IncidentState.Succeeded : IncidentState.Running;
            Assert.Equal(expected, panel.State);
        }
    }

    [Fact]
    public void A_strike_that_hits_breaks_a_panel()
    {
        var (weather, game, _) = CreateWorld(AlwaysHits);

        weather.ForceStrike();

        var panel = Assert.Single(game.Incidents);
        Assert.IsType<DamagedSolarPanel>(panel);
        Assert.Equal(IncidentState.Running, panel.State);
    }

    [Fact]
    public void A_strike_that_misses_breaks_nothing()
    {
        var (weather, game, _) = CreateWorld(NeverHits);

        weather.ForceStrike();

        Assert.Empty(game.Incidents);
    }

    [Fact]
    public void A_strike_still_hits_while_another_incident_runs()
    {
        var (weather, game, _) = CreateWorld(AlwaysHits);
        game.Launch(new BrokenDisk());

        weather.ForceStrike();

        Assert.Contains(game.Incidents, incident => incident is DamagedSolarPanel { State: IncidentState.Running });
    }

    [Fact]
    public void Two_strikes_break_two_different_panels()
    {
        var (weather, game, _) = CreateWorld(AlwaysHits);

        weather.ForceStrike();
        weather.ForceStrike();

        var targets = game.Incidents.OfType<DamagedSolarPanel>().Select(panel => panel.Target).ToList();
        Assert.Equal(2, targets.Count);
        Assert.NotEqual(targets[0], targets[1]);
    }

    [Fact]
    public void Once_every_panel_is_broken_a_strike_breaks_nothing_more()
    {
        var (weather, game, panels) = CreateWorld(AlwaysHits);

        for (var i = 0; i < panels.All.Count + 1; i++)
        {
            weather.ForceStrike();
        }

        var targets = game.Incidents.OfType<DamagedSolarPanel>().Select(panel => panel.Target);
        Assert.Equal(panels.All.Count, targets.Distinct().Count());
        Assert.Equal(panels.All.Count, game.Incidents.Count);
    }

    [Fact]
    public void Repairing_one_panel_leaves_the_other_broken()
    {
        var (weather, game, _) = CreateWorld(AlwaysHits);
        weather.ForceStrike();
        weather.ForceStrike();
        var first = (DamagedSolarPanel)game.Incidents[0];
        var second = (DamagedSolarPanel)game.Incidents[1];
        MakeReady(first);

        bool repaired = game.RepairPanel(game.Players[0], first.Target!);

        Assert.True(repaired);
        Assert.Equal(IncidentState.Succeeded, first.State);
        Assert.Equal(IncidentState.Running, second.State);
    }

    [Fact]
    public void Repairing_a_panel_that_is_not_broken_does_nothing()
    {
        var (weather, game, panels) = CreateWorld(AlwaysHits);
        weather.ForceStrike();
        var broken = ((DamagedSolarPanel)game.Incidents[0]).Target;
        var intact = panels.All.First(panel => panel != broken);

        bool repaired = game.RepairPanel(game.Players[0], intact);

        Assert.False(repaired);
        Assert.Equal(IncidentState.Running, game.Incidents[0].State);
    }

    [Fact]
    public void Once_the_panel_is_repaired_lightning_can_break_it_again()
    {
        var (weather, game, _) = CreateWorld(AlwaysHits);
        weather.ForceStrike();
        MakeReady((DamagedSolarPanel)game.Incidents[0]);
        game.Repair(game.Players[0], PlayerAction.RepairPanel);

        weather.ForceStrike();

        Assert.Equal(2, game.Incidents.Count(incident => incident is DamagedSolarPanel));
    }

    [Fact]
    public void By_default_some_strikes_hit_and_some_miss()
    {
        Assert.InRange(LightningDamage.DefaultHitChance, 0.01, 0.99);
    }

    private static void MakeReady(DamagedSolarPanel panel)
    {
        panel.PutOut();
        foreach (var piece in panel.Pieces)
        {
            panel.Place(piece, piece);
        }
    }

    private static (WeatherSystem Weather, Game Game, SolarArray Panels) CreateWorld(double hitChance)
    {
        var weather = new WeatherSystem(WeatherKind.Storm, Seed);
        var game = new Game(new PlayerProfile("Bilal"));
        var panels = new SolarArray(new Random(Seed));
        var damage = new LightningDamage(game, panels, new Random(Seed), hitChance);
        weather.LightningStruck += damage.Strike;
        return (weather, game, panels);
    }
}
