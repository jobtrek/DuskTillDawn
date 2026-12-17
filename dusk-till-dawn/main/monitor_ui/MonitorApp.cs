using System.Collections.Generic;
using Godot;
using DuskTillDawn.Core;

public enum Metric
{
    Power,
    Heat,
    Traffic,
    Disk,
    Sla,
}

// dusk-till-dawn/main/monitor_ui/MonitorApp.cs
// The window only shows values and emits signals: MonitoringController reads GameState and decides.
public partial class MonitorApp : Control
{
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;

    private readonly Dictionary<Metric, Row> _rows = new();
    private readonly Dictionary<string, ServerRow> _serverRows = new();
    private readonly List<(Godot.Button Tab, Control Page)> _tabs = new();
    private VBoxContainer _list = null!;
    private VBoxContainer _servers = null!;
    private BlockReveal _reveal = null!;
    private Tween? _openTween;

    private sealed record Row(ColorRect Fill, HistoryGraph Graph, Label Value, string Unit);
    private sealed record ServerRow(Label Status, Label Clients, Label Load);

    public override void _Ready()
    {
        _list = GetNode<VBoxContainer>("Body/Pages/Rows");
        _servers = GetNode<VBoxContainer>("Body/Pages/Servers");
        _reveal = GetNode<BlockReveal>("BlockReveal");

        AddRow(Metric.Power, "Power", "%");
        AddRow(Metric.Heat, "Heat", "°C");
        AddRow(Metric.Traffic, "Traffic", "%");
        AddRow(Metric.Disk, "Disk", "%");
        AddRow(Metric.Sla, "SLA", "%");

        _servers.AddChild(MakeServerLine("SERVER", "STATUS", "CLIENTS", "LOAD", "SoftLabel").Line);

        var tabs = GetNode<HBoxContainer>("Body/Pages/Tabs");
        AddTab(tabs, "Metrics", _list);
        AddTab(tabs, "Servers", _servers);
        SelectTab(_list);

        var close = GetNode<Godot.Button>("TitleBar/Close");
        close.Pressed += () => EmitSignal(SignalName.CloseRequested);
        UiMotion.AddHover(close);

        Resized += () => PivotOffset = Size / 2f;
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree())
            {
                PlayOpen();
            }
        };
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (UiMotion.TryConsumeClose(this, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    /// <summary>Shows the real value as text; danger (0..1) drives the bar fill and colour.</summary>
    public void SetMetric(Metric metric, double value, float danger)
    {
        var row = _rows[metric];
        danger = Mathf.Clamp(danger, 0f, 1f);

        row.Value.Text = $"{value:0} {row.Unit}";
        row.Value.AddThemeColorOverride("font_color", DangerInk(danger));
        row.Fill.AnchorRight = danger;
        row.Fill.Color = DangerColor(danger);
    }

    // Each danger (0..1) is one sample of the last in-game hours, oldest first, drawn in the bar's colours.
    public void SetHistory(Metric metric, IReadOnlyList<float> dangers)
    {
        _rows[metric].Graph.SetDangers(dangers, DangerColor);
    }

    public void SetServers(IReadOnlyList<Server> servers)
    {
        foreach (var server in servers)
        {
            if (!_serverRows.TryGetValue(server.Name, out var row))
            {
                var made = MakeServerLine(server.Name, "", "", "", "");
                _servers.AddChild(made.Line);
                row = made.Row;
                _serverRows[server.Name] = row;
            }

            string color = server.Status switch
            {
                ServerHealth.Down => "bad_ink",
                ServerHealth.Warn => "warn_ink",
                _ => "good_ink",
            };
            row.Status.Text = server.Status.ToString().ToUpperInvariant();
            row.Status.AddThemeColorOverride("font_color", UiTheme.Color(color));
            row.Clients.Text = string.Join(", ", server.Clients);
            row.Load.Text = server.Status == ServerHealth.Down ? "—" : $"{server.Load * 100:0} %";
            row.Load.AddThemeColorOverride("font_color", UiTheme.Color(server.Load > 1 ? "bad_ink" : "ink"));
        }
    }

    private static Color DangerColor(float t)
    {
        return Blend(t, "good", "warn", "bad");
    }

    // Text needs darker shades than the bars to stay readable on the window.
    private static Color DangerInk(float t)
    {
        return Blend(t, "good_ink", "warn_ink", "bad_ink");
    }

    private static Color Blend(float t, string good, string warn, string bad)
    {
        Color middle = UiTheme.Color(warn);
        return t < 0.5f
            ? UiTheme.Color(good).Lerp(middle, t * 2f)
            : middle.Lerp(UiTheme.Color(bad), (t - 0.5f) * 2f);
    }

    private void AddRow(Metric metric, string name, string unit)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 10);
        line.SizeFlagsVertical = SizeFlags.ExpandFill;

        var label = MakeLabel(name);
        label.CustomMinimumSize = new Vector2(80, 0);
        line.AddChild(label);

        var bar = new ColorRect
        {
            Color = UiTheme.Color("bar_empty"),
            CustomMinimumSize = new Vector2(0, 14),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var fill = new ColorRect { Color = UiTheme.Color("good"), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddChild(fill);
        fill.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        fill.AnchorRight = 0f;
        line.AddChild(bar);

        var graph = new HistoryGraph
        {
            CustomMinimumSize = new Vector2(120, 22),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        line.AddChild(graph);

        var value = MakeLabel("");
        value.CustomMinimumSize = new Vector2(64, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        line.AddChild(value);

        _list.AddChild(line);
        _rows[metric] = new Row(fill, graph, value, unit);
    }

    private static (HBoxContainer Line, ServerRow Row) MakeServerLine(
        string name, string status, string clients, string load, StringName variation)
    {
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 10);

        var nameLabel = MakeLabel(name);
        nameLabel.CustomMinimumSize = new Vector2(80, 0);
        var statusLabel = MakeLabel(status);
        statusLabel.CustomMinimumSize = new Vector2(80, 0);
        var clientsLabel = MakeLabel(clients);
        clientsLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        clientsLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        clientsLabel.ClipText = true;
        var loadLabel = MakeLabel(load);
        loadLabel.CustomMinimumSize = new Vector2(50, 0);
        loadLabel.HorizontalAlignment = HorizontalAlignment.Right;

        foreach (var label in new[] { nameLabel, statusLabel, clientsLabel, loadLabel })
        {
            label.ThemeTypeVariation = variation;
            line.AddChild(label);
        }
        return (line, new ServerRow(statusLabel, clientsLabel, loadLabel));
    }

    private void AddTab(HBoxContainer tabs, string text, Control page)
    {
        var tab = new Godot.Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
        };
        tab.Pressed += () => SelectTab(page);
        UiMotion.AddHover(tab);
        tabs.AddChild(tab);
        _tabs.Add((tab, page));
    }

    private void SelectTab(Control page)
    {
        foreach (var (tab, tabPage) in _tabs)
        {
            bool selected = tabPage == page;
            tabPage.Visible = selected;
            tab.ThemeTypeVariation = selected ? "TabButtonSelected" : "TabButton";
        }
    }

    private static Label MakeLabel(string text)
    {
        return new Label
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayWindowOpen(this, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
