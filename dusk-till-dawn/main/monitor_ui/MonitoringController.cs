using System;
using System.Collections.Generic;
using Godot;
using DuskTillDawn.Core;

/// <summary>
/// Glue between the desk computer, the GameState values and the monitoring window.
/// Lives as a child of ComputerMenu: opens the window on MonitoringPressed and keeps it updated.
/// </summary>
public partial class MonitoringController : Node
{
    private const double Empty = 0;
    private const double Full = 100;

    private GameState _state = null!;
    private MonitorApp _app = null!;
    private readonly Dictionary<Metric, int> _historyShown = new();

    public override void _Ready()
    {
        // global:: because "Main" alone could resolve to the DuskTillDawn.Main namespace.
        _state = ((global::Main)GetTree().CurrentScene).State;

        var menu = GetParent<ComputerMenu>();
        _app = menu.GetNode<MonitorApp>("Map/Screen/MonitorApp");
        _app.Hide();

        menu.MonitoringPressed += OpenMonitor;
        // Only one app window at a time: the mail window sits in the same spot.
        menu.MailPressed += () => _app.Hide();
        menu.AdminPressed += () => _app.Hide();
        menu.BlackjackPressed += () => _app.Hide();
        menu.ShopPressed += () => _app.Hide();
        menu.TerminalPressed += () => _app.Hide();
        // Player walked away from the computer: close the window too.
        menu.VisibilityChanged += () =>
        {
            if (!menu.IsVisibleInTree())
            {
                _app.Hide();
            }
        };
        _app.CloseRequested += () => _app.Hide();
    }

    public override void _Process(double delta)
    {
        if (_app.IsVisibleInTree())
        {
            Refresh();
        }
    }

    private void OpenMonitor()
    {
        _historyShown.Clear();
        Refresh();
        _app.Show();
        _state.Tutorial.Guided?.OpenMonitoring();
    }

    private void Refresh()
    {
        ShowMetric(Metric.Power, _state.Power, _state.PowerHistory);
        ShowMetric(Metric.Heat, _state.Heat, _state.HeatHistory);
        ShowMetric(Metric.Traffic, _state.Traffic, _state.TrafficHistory);
        ShowMetric(Metric.Disk, _state.Disk, _state.DiskHistory);
        ShowMetric(Metric.Sla, _state.Sla, _state.SlaHistory);
        _app.SetServers(_state.Servers.All);
    }

    // The bar and the graph read the same danger scale, so they always agree.
    private void ShowMetric(Metric metric, double value, ValueHistory history)
    {
        _app.SetMetric(metric, value, Danger(metric, value));

        if (_historyShown.TryGetValue(metric, out int shown) && shown == history.TotalAdded)
        {
            return;
        }

        _historyShown[metric] = history.TotalAdded;
        var dangers = new List<float>(history.Values.Count);
        foreach (double sample in history.Values)
        {
            dangers.Add(Danger(metric, sample));
        }

        _app.SetHistory(metric, dangers);
    }

    private static float Danger(Metric metric, double value)
    {
        return metric switch
        {
            Metric.Power => MonitorDanger.Danger(Full, Empty, value),
            Metric.Heat => MonitorDanger.Danger(ServerRoom.MinHeat, ServerRoom.ShutdownHeat, value),
            Metric.Traffic => MonitorDanger.Danger(ServerRoom.NormalTraffic, Full, value),
            Metric.Disk => MonitorDanger.Danger(Empty, Full, value),
            Metric.Sla => MonitorDanger.Danger(Full, Empty, value),
            _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, null),
        };
    }
}
