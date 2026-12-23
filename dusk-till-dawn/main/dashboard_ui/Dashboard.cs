using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

/// <summary>
/// Small HUD panel (top right): failures out of 3 and every running or recovering incident with its room and timer.
/// Main calls ShowGame every frame while the dashboard is visible. The dashboard only reads the game and the room; it never changes them.
/// </summary>
public partial class Dashboard : CanvasLayer
{
    private const double UrgentSeconds = 15;

    [Export] public float AppearDuration = 0.4f;
    [Export] public float PopDuration = 0.25f;
    [Export] public float PulseSeconds = 1.6f;

    private Control _panel = null!;
    private Label _failuresValue = null!;
    private Label _title = null!;
    private VBoxContainer _alertList = null!;

    private readonly List<AlertRow> _rows = new();
    private double _pulseTime;
    private int _failures = -1;
    private bool? _lost;
    private readonly Dictionary<Control, Tween> _popTweens = new();

    public override void _Ready()
    {
        _panel = GetNode<Control>("%Panel");
        _failuresValue = GetNode<Label>("%FailuresValue");
        _title = GetNode<Label>("%Title");
        _alertList = GetNode<VBoxContainer>("%AlertList");
        PlayAppear();
    }

    // Urgent rows breathe slowly: pressure, not panic.
    public override void _Process(double delta)
    {
        _pulseTime += delta;
        float t = (1f - Mathf.Cos((float)_pulseTime * Mathf.Tau / PulseSeconds)) / 2f;
        Color shade = Colors.White.Lerp(UiTheme.Color("urgent_shade"), t);
        foreach (AlertRow row in _rows)
        {
            row.Pulse(shade);
        }
    }

    public void ShowGame(Game game, ServerRoom room)
    {
        ShowFailures(game.Failures, game.IsLost);
        ShowAlerts(game, room);
    }

    private void ShowFailures(int failures, bool lost)
    {
        if (failures == _failures && lost == _lost)
        {
            return;
        }

        bool firstShow = _failures < 0;
        bool increased = failures > _failures;
        _failures = failures;
        _lost = lost;
        _failuresValue.Text = lost ? $"{failures} / {Game.MaxFailures}  GAME OVER" : $"{failures} / {Game.MaxFailures}";
        _failuresValue.SelfModulate = lost ? UiTheme.LossTint : Colors.White;

        if (!firstShow && increased)
        {
            UiMotion.Pop(_failuresValue, UiTheme.LossTint, PopDuration, _popTweens);
        }
    }

    private void ShowAlerts(Game game, ServerRoom room)
    {
        IReadOnlyList<Incident> incidents = game.Incidents;
        int shown = 0;
        for (int i = 0; i < incidents.Count; i++)
        {
            Incident incident = incidents[i];
            // A recovering Incident is not Resolved yet, so it stays listed until the room is back to normal.
            if (incident.State is not (IncidentState.Running or IncidentState.Recovering))
            {
                continue;
            }

            if (shown == _rows.Count)
            {
                _rows.Add(new AlertRow(_alertList));
            }

            _rows[shown].Show(incident, game, room);
            shown++;
        }

        for (int i = shown; i < _rows.Count; i++)
        {
            _rows[i].Hide();
        }

        _alertList.Visible = shown > 0;
        _title.Text = shown > 0 ? "To fix" : "All good";
    }

    // The panel slides in from the right when the game starts.
    private void PlayAppear()
    {
        UiMotion.SlideIn(_panel, new Vector2(80f, 0f), AppearDuration);
    }

    private static string RoomName(Room room)
    {
        return room switch
        {
            Room.Roof => "Roof",
            Room.Control => "Control room",
            _ => "Server room",
        };
    }

    /// <summary>One line of the alert list. Texts change only when the shown value changes.</summary>
    private sealed class AlertRow
    {
        private const string RecoveringLabel = "Recovering";
        private const string ServersOffLabel = "Servers off";
        private const string NoSpareLabel = "No spare";
        private const string NoLimitLabel = "No limit";

        private static readonly StringName CalmRow = "AlertRow";
        private static readonly StringName UrgentRow = "AlertRowUrgent";
        private static readonly StringName SoftText = "SoftLabel";
        private static readonly StringName ValueText = "ValueLabel";
        private static readonly StringName UrgentText = "UrgentValueLabel";

        private readonly PanelContainer _row;
        private readonly Label _alert;
        private readonly Label _room;
        private readonly Label _time;
        private Incident? _incident;
        private int _seconds = -1;
        private string? _waitLabel;
        private bool _urgent;

        public AlertRow(VBoxContainer parent)
        {
            _row = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, ThemeTypeVariation = CalmRow };
            var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 10);
            var texts = new VBoxContainer
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            texts.AddThemeConstantOverride("separation", -2);
            _alert = new Label { TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            _room = new Label();
            _time = new Label { VerticalAlignment = VerticalAlignment.Center, SizeFlagsVertical = Control.SizeFlags.Fill };
            texts.AddChild(_alert);
            texts.AddChild(_room);
            line.AddChild(texts);
            line.AddChild(_time);
            _row.AddChild(line);
            parent.AddChild(_row);
        }

        public void Show(Incident incident, Game game, ServerRoom room)
        {
            _row.Visible = true;
            string? waitLabel = WaitLabel(incident, game, room);
            if (incident != _incident || waitLabel != _waitLabel)
            {
                _incident = incident;
                _waitLabel = waitLabel;
                _seconds = -1;
                bool calm = waitLabel == RecoveringLabel;
                _alert.Text = incident.Alert;
                _alert.ThemeTypeVariation = calm ? SoftText : "";
                _room.Text = RoomName(incident.Room);
                SetUrgent(false);
                if (waitLabel != null)
                {
                    _time.Text = waitLabel;
                    _time.ThemeTypeVariation = calm ? SoftText : "";
                }
            }

            // The timer is stopped while it recovers or waits for a spare: a label instead of a countdown.
            if (waitLabel != null)
            {
                return;
            }

            // The tutorial's guided Incident cannot run out, so there is nothing to count down.
            if (!incident.HasTimeLimit)
            {
                _time.Text = NoLimitLabel;
                _time.ThemeTypeVariation = "";
                return;
            }

            int seconds = Mathf.CeilToInt(incident.TimeRemaining);
            if (seconds == _seconds)
            {
                return;
            }

            _seconds = seconds;
            _time.Text = $"{seconds / 60}:{seconds % 60:00}";
            SetUrgent(seconds <= UrgentSeconds);
        }

        public void Pulse(Color shade)
        {
            _row.SelfModulate = _urgent ? shade : Colors.White;
        }

        private void SetUrgent(bool urgent)
        {
            _urgent = urgent;
            _row.ThemeTypeVariation = urgent ? UrgentRow : CalmRow;
            _room.ThemeTypeVariation = urgent ? "" : SoftText;
            _time.ThemeTypeVariation = urgent ? UrgentText : ValueText;
        }

        // Recovering is calm (the player did their part); "Servers off" is a symptom that still needs the player.
        // A symptom, never the fix (docs/player-flow/challenges.md, Warning mails).
        private static string? WaitLabel(Incident incident, Game game, ServerRoom room)
        {
            if (game.IsWaitingForSpare(incident))
            {
                return NoSpareLabel;
            }

            if (incident.State != IncidentState.Recovering)
            {
                return null;
            }

            return room.CanReboot ? ServersOffLabel : RecoveringLabel;
        }

        public void Hide()
        {
            _row.Visible = false;
            _incident = null;
        }
    }
}
