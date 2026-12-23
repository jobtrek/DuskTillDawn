using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

/// <summary>
/// The always-on HUD: a framed status bar (clock, SLA, points) and the end-of-night banner.
/// Main calls ShowState every frame. The HUD only displays the state; it never changes the game.
/// </summary>
public partial class Hud : CanvasLayer
{
    private const double NightSurvivedBannerSeconds = 5;
    // About 5 real seconds (one in-game hour is 50 real seconds).
    private const double NightStartBannerInGameMinutes = 6;
    private const double NightStartHour = 20;
    private const double NightEndHour = 8;
    private const double SlaDangerPercent = 25;
    private const string SlaLostMessage = "SLA at 0 %: the company is bankrupt";
    private static readonly string FailuresLostMessage = $"{Game.MaxFailures} incidents missed: the company is bankrupt";

    [Export] public float AppearDuration = 0.4f;
    [Export] public float PopDuration = 0.25f;
    [Export] public float BannerDuration = 0.35f;
    [Export] public float ToastSeconds = 3f;
    [Export] public float ToastFadeDuration = 0.4f;
    [Export] public Texture2D SunIcon = null!;
    [Export] public Texture2D MoonIcon = null!;

    // Set while the player sits at the desk computer, where the inbox already shows new mail.
    public bool MailToastMuted { get; set; }

    private static readonly Color Flash = new(1.6f, 1.6f, 1.6f);

    private Control _statusBar = null!;
    private TextureRect _clockIcon = null!;
    private Label _clockValue = null!;
    private Label _slaValue = null!;
    private SlaBar _slaBar = null!;
    private Label _pointsValue = null!;
    private Control _banner = null!;
    private Label _bannerLabel = null!;
    private Control _mailToast = null!;
    private Label _mailToastLabel = null!;
    private Control _roofToast = null!;
    private Label _roofToastLabel = null!;
    private Control _dockToast = null!;
    private Label _dockToastLabel = null!;

    private readonly Dictionary<Control, Tween> _popTweens = new();
    private Tween? _bannerTween;
    private Tween? _toastTween;
    private Tween? _roofToastTween;
    private Tween? _dockToastTween;
    // Mails the current toast is announcing; a second arrival while it shows adds up instead of hiding the first.
    private int _toastMails;
    private GameState _state = null!;
    private Game _game = null!;
    private bool? _isNight;
    private int _clockMinute = -1;
    private double _sla = double.NaN;
    private int? _points;
    private string? _message;
    private bool _slaDanger;
    private double _pulseTime;

    public override void _Ready()
    {
        _statusBar = GetNode<Control>("%StatusBar");
        _clockIcon = GetNode<TextureRect>("%ClockIcon");
        _clockValue = GetNode<Label>("%ClockValue");
        _slaValue = GetNode<Label>("%SlaValue");
        _slaBar = GetNode<SlaBar>("%SlaBar");
        _pointsValue = GetNode<Label>("%PointsValue");
        _banner = GetNode<Control>("%Banner");
        _bannerLabel = GetNode<Label>("%BannerLabel");
        _mailToast = GetNode<Control>("%MailToast");
        _mailToastLabel = GetNode<Label>("%MailToastLabel");
        _roofToast = GetNode<Control>("%RoofToast");
        _roofToastLabel = GetNode<Label>("%RoofToastLabel");
        _dockToast = GetNode<Control>("%DockToast");
        _dockToastLabel = GetNode<Label>("%DockToastLabel");

        _banner.Resized += () => _banner.PivotOffset = _banner.Size / 2f;
        _mailToast.Resized += () => _mailToast.PivotOffset = _mailToast.Size / 2f;
        _roofToast.Resized += () => _roofToast.PivotOffset = _roofToast.Size / 2f;
        _dockToast.Resized += () => _dockToast.PivotOffset = _dockToast.Size / 2f;
        PlayAppear();

        var main = (Main)GetTree().CurrentScene;
        _state = main.State;
        _game = main.Game;
        _state.MailReceived += OnMailReceived;
        _state.SolarPanels.PanelGotDirty += OnPanelGotDirty;
        _game.IncidentLaunched += OnIncidentLaunched;
    }

    public override void _ExitTree()
    {
        _state.MailReceived -= OnMailReceived;
        _state.SolarPanels.PanelGotDirty -= OnPanelGotDirty;
        _game.IncidentLaunched -= OnIncidentLaunched;
    }

    // The roof is out of sight from the other floors, so the player learns about it here.
    private void OnPanelGotDirty(SolarPanel panel)
    {
        ShowRoofToast($"{panel.Name} is dirty");
    }

    private void OnIncidentLaunched(Incident incident)
    {
        if (incident is DamagedSolarPanel damaged)
        {
            ShowRoofToast($"{damaged.Target?.Name ?? "A solar panel"} is damaged");
        }
    }

    private void OnMailReceived(Mail mail)
    {
        if (!MailToastMuted)
        {
            ShowMailToast(1);
        }
    }

    public override void _Process(double delta)
    {
        if (!_slaDanger)
        {
            return;
        }

        // Low SLA: the number pulses red.
        _pulseTime += delta;
        float t = (Mathf.Sin((float)_pulseTime * 6f) + 1f) / 2f;
        _slaValue.SelfModulate = Colors.White.Lerp(UiTheme.LossTint, t);
    }

    public void ShowState(GameState state, Game game, GamePhase phase, int night)
    {
        ShowClock(state);
        ShowSla(state.Sla);
        ShowPoints(state.Points);
        ShowBanner(EndMessage(state, game, phase, night));
    }

    // Only the count, never sender or subject: the player has to go to the computer to judge a mail.
    public void ShowMailToast(int newMails)
    {
        bool showing = _mailToast.Visible;
        _toastMails = showing ? _toastMails + newMails : newMails;
        _mailToastLabel.Text = _toastMails == 1 ? "New mail" : $"{_toastMails} new mails";

        _toastTween?.Kill();
        _toastTween = PopToast(_mailToast, HideMailToast);
    }

    // The newest roof event replaces the text; several panels at once still get one toast.
    private void ShowRoofToast(string text)
    {
        _roofToastLabel.Text = text;
        _roofToastTween?.Kill();
        _roofToastTween = PopToast(_roofToast, () => _roofToast.Visible = false);
    }

    // Never muted at the computer: the Dock is out of sight from the desk.
    public void ShowDockToast(int parcels)
    {
        _dockToastLabel.Text = parcels == 1 ? "A Parcel is at the Dock" : $"{parcels} Parcels are at the Dock";
        _dockToastTween?.Kill();
        _dockToastTween = PopToast(_dockToast, () => _dockToast.Visible = false);
    }

    private Tween PopToast(Control toast, System.Action hide)
    {
        bool showing = toast.Visible;
        toast.Visible = true;
        toast.PivotOffset = toast.Size / 2f;
        // Already on screen: a small bump, so the new text gets noticed without a full re-entry.
        toast.Scale = Vector2.One * (showing ? 1.15f : 0.6f);
        if (!showing)
        {
            toast.Modulate = Colors.Transparent;
        }

        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(toast, "scale", Vector2.One, PopDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(toast, "modulate", Colors.White, PopDuration * 0.6f);
        tween.Chain().TweenInterval(ToastSeconds);
        tween.Chain().TweenProperty(toast, "modulate", Colors.Transparent, ToastFadeDuration);
        tween.Chain().TweenCallback(Callable.From(hide));
        return tween;
    }

    public void HideMailToast()
    {
        _toastTween?.Kill();
        _mailToast.Visible = false;
        _toastMails = 0;
    }

    private void ShowClock(GameState state)
    {
        int minute = (int)state.MinutesSinceNightStart;
        if (minute != _clockMinute)
        {
            _clockMinute = minute;
            _clockValue.Text = state.ClockText;
        }

        double hour = state.HourOfDay;
        bool night = hour >= NightStartHour || hour < NightEndHour;
        if (night == _isNight)
        {
            return;
        }

        bool firstShow = _isNight == null;
        _isNight = night;
        _clockIcon.Texture = night ? MoonIcon : SunIcon;
        if (!firstShow)
        {
            UiMotion.Pop(_clockIcon, Colors.White, PopDuration, _popTweens);
        }
    }

    private void ShowSla(double sla)
    {
        if (sla == _sla)
        {
            return;
        }

        bool dropped = sla < _sla;
        _sla = sla;
        _slaValue.Text = $"{sla:0.0} %";
        _slaBar.Value = sla;

        _slaDanger = sla < SlaDangerPercent;
        if (!_slaDanger)
        {
            _slaValue.SelfModulate = Colors.White;
        }

        if (dropped)
        {
            UiMotion.Pop(_slaBar, Flash, PopDuration, _popTweens, scaleFrom: 1f);
        }
    }

    private void ShowPoints(int points)
    {
        if (points == _points)
        {
            return;
        }

        int? previous = _points;
        _points = points;
        _pointsValue.Text = points.ToString();
        if (previous != null)
        {
            UiMotion.Pop(_pointsValue, points < previous ? UiTheme.LossTint : UiTheme.GainTint, PopDuration, _popTweens);
        }
    }

    private void ShowBanner(string? message)
    {
        if (message == _message)
        {
            return;
        }

        _message = message;
        _bannerTween?.Kill();
        _bannerTween = CreateTween().SetParallel();

        if (message == null)
        {
            _bannerTween.TweenProperty(_banner, "modulate", Colors.Transparent, BannerDuration * 0.6f);
            _bannerTween.Chain().TweenCallback(Callable.From(() => _banner.Visible = false));
            return;
        }

        _bannerLabel.Text = message;
        _bannerLabel.SelfModulate = message == SlaLostMessage || message == FailuresLostMessage ? UiTheme.LossTint : Colors.White;
        _banner.Visible = true;
        _banner.PivotOffset = _banner.Size / 2f;
        _banner.Scale = Vector2.One * 0.6f;
        _banner.RotationDegrees = -4f;
        _banner.Modulate = Colors.Transparent;

        _bannerTween.TweenProperty(_banner, "modulate", Colors.White, BannerDuration * 0.6f);
        _bannerTween.TweenProperty(_banner, "scale", Vector2.One, BannerDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _bannerTween.TweenProperty(_banner, "rotation_degrees", 0f, BannerDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    // The status bar drops in from above the screen when the game starts.
    private void PlayAppear()
    {
        UiMotion.SlideIn(_statusBar, new Vector2(0f, -80f), AppearDuration);
    }

    // The night is lost two ways: the SLA hits 0 %, or too many incidents are missed.
    private static string? EndMessage(GameState state, Game game, GamePhase phase, int night)
    {
        if (phase == GamePhase.Lost)
        {
            return game.IsLost ? FailuresLostMessage : SlaLostMessage;
        }

        // From night 2 the next night starts by itself at 20:00, so the player is told which one it is.
        if (phase == GamePhase.Night && night > NightPlan.FirstNight
            && state.MinutesSinceNightStart < NightStartBannerInGameMinutes)
        {
            return $"Night {night}";
        }

        // Shown for a few seconds at 08:00, then the day goes on without the banner.
        return phase == GamePhase.Day && state.RealSecondsSinceNightEnded < NightSurvivedBannerSeconds
            ? "You survived the night"
            : null;
    }
}
