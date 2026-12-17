using System;
using DuskTillDawn.Core;
using Godot;

public partial class Main : Node3D
{
    private readonly GameState _state;
    private Hud _hud = null!;

    // Incidents and failures (issue #35). The game uses the GameState player, so there is one points source.
    private readonly Game _game;
    private readonly IncidentSpawner _spawner;
    private readonly LightningDamage _lightningDamage;
    private readonly IncidentPool _incidents;
    private readonly ElectricalFaultRisk _faultRisk;
    private readonly Run _run;
    private NightLog _nightLog = new();
    private bool _nightLogWritten;
    private Dashboard? _dashboard;
    private Control? _computerMenu;
    private int _debugIncidentCount;

    // The report is frozen when the night ends, so repairs during the day do not change it.
    private const string NightReportScenePath = "res://main/night_report_ui/night_report.tscn";
    private const string NightIntroScenePath = "res://main/night_intro_ui/night_intro.tscn";
    private const string ComputerMarkerScenePath = "res://main/computer_marker_ui/computer_marker.tscn";
    private const string PointsPopupScenePath = "res://main/points_popup_ui/points_popup.tscn";
    private const double NightReportSeconds = 15;
    private NightReportPanel _nightReportPanel = null!;
    private NightReport? _nightReport;

    private const string RunWonScenePath = "res://main/run_won_ui/run_won.tscn";
    private const string MainMenuScenePath = "res://main/main_menu_ui/main_menu.tscn";
    private RunWonPanel _runWonPanel = null!;

    public GameState State => _state;
    public Game Game => _game;
    public Run Run => _run;
    public PhishingIncidents Phishing { get; }

    public Main()
    {
        _state = new GameState(playTutorial: true);
        _game = new Game(_state.Player, _state.Upgrades);
        _lightningDamage = new LightningDamage(_state.Weather, _game, _state.SolarPanels, new Random());
        _game.IncidentSucceeded += incident => _state.RestoreSla(incident.SlaRestoredOnSuccess);
        _game.IncidentLaunched += _state.ReceiveWarning;
        NightPlan plan = NightPlan.For(NightPlan.FirstNight, _state.Servers);
        Phishing = new PhishingIncidents(_state, _game, plan.FakeEmails);
        _incidents = new IncidentPool(plan.Kinds);
        _spawner = new IncidentSpawner(_game, plan.SpawnIntervalSeconds, () => _incidents.PickRandom());
        _run = new Run(_state, _game, Phishing, _spawner, _incidents);
        _faultRisk = new ElectricalFaultRisk(_game);
        _state.ServerRoom.StartNight();
    }

    private const string MailSchedulePath = "res://main/mail_ui/emails.json";
    private const string NightLogFolder = "user://night_logs";
    private const double SunriseHour = 8;
    private const double SunsetHour = 20;
    private const double SunFadeDegrees = 10;
    private const double SunMinElevationDegrees = 5;
    private const double ShadowFadeDegrees = 10;
    private const double SunWhiteFromDegrees = 30;
    private const double DiskFadeDegrees = 1;

    private const float MoonDistance = 900f;

    // One in-game minute: the sky changes too slowly for a smaller step to show.
    private const double SkyStepHours = 1.0 / 60;
    private const float SkyStepRain = 0.01f;
    private double _skyHour = double.NaN;
    private float _skyRain;

    private static readonly StringName SkyTopColor = "sky_top_color";
    private static readonly StringName SkyHorizonColor = "sky_horizon_color";
    private static readonly StringName GroundHorizonColor = "ground_horizon_color";
    private static readonly StringName GroundBottomColor = "ground_bottom_color";
    private static readonly StringName SunDirection = "sun_direction";
    private static readonly StringName SunColor = "sun_color";
    private static readonly StringName SunSizeDegrees = "sun_size_degrees";
    private static readonly StringName SunVisibility = "sun_visibility";
    private static readonly StringName StarVisibility = "star_visibility";

    // Tunable in the Inspector (select the Main node). The daytime values live on the nodes themselves:
    // the lights' Energy and Color, and the WorldEnvironment's sky colours and energies.
    [ExportGroup("Sunrise & Sunset")]
    [Export] public Color SunHorizonColor { get; set; } = new(1f, 0.55f, 0.25f);

    // Night lighting: dark, but still readable.
    [ExportGroup("Night")]
    [Export] public Color NightSkyTopColor { get; set; } = new("#141738");
    [Export] public Color NightSkyHorizonColor { get; set; } = new("#363a78");
    [Export] public Color NightAmbientColor { get; set; } = new("#5a5c94");
    [Export(PropertyHint.Range, "0,4,0.05")] public float NightAmbientEnergy { get; set; } = 0.75f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float NightStars { get; set; } = 0.45f;

    // The glow after sunset and before sunrise: the sky tells the player how much of the shift is left.
    [ExportGroup("Dusk & Dawn")]
    [Export] public Color DuskSkyTopColor { get; set; } = new("#43307a");
    [Export] public Color DuskSkyHorizonColor { get; set; } = new("#f0905f");
    [Export] public Color DuskAmbientColor { get; set; } = new("#a5748c");
    [Export] public Color DawnSkyTopColor { get; set; } = new("#5c5aa6");
    [Export] public Color DawnSkyHorizonColor { get; set; } = new("#f5a3ac");
    [Export] public Color DawnAmbientColor { get; set; } = new("#a98aa8");
    [Export(PropertyHint.Range, "0.5,6,0.5")] public double TwilightHours { get; set; } = 3;

    // How much of the sky the moon and the sun's disk cover, in degrees (the real ones are about 0.5).
    [ExportGroup("Moon")]
    [Export(PropertyHint.Range, "0.5,45,0.5")] public float MoonSizeDegrees { get; set; } = 12f;

    private DirectionalLight3D _sun = null!;
    private float _sunEnergy;
    private DirectionalLight3D _moon = null!;
    private float _moonEnergy;
    private Node3D _moonBody = null!;
    private Godot.Environment _environment = null!;
    private float _dayAmbientEnergy;
    private ShaderMaterial _skyMaterial = null!;
    private Color _daySkyTopColor;
    private Color _daySkyHorizonColor;
    private Color _dayGroundHorizonColor;
    private Color _dayGroundBottomColor;
    private Rain _rain = null!;
    private RainLook _rainLook = null!;
    private RainSound _rainSound = null!;
    private Lightning _lightning = null!;

    public override void _Ready()
    {
        _clockSpeed = ReadClockSpeed();
        _hud = GetNode<Hud>("Hud");
        _nightReportPanel = GD.Load<PackedScene>(NightReportScenePath).Instantiate<NightReportPanel>();
        AddChild(_nightReportPanel);
        _nightReportPanel.MainMenuPressed += GoToMainMenu;
        _runWonPanel = GD.Load<PackedScene>(RunWonScenePath).Instantiate<RunWonPanel>();
        AddChild(_runWonPanel);
        _runWonPanel.MainMenuPressed += GoToMainMenu;
        AddChild(GD.Load<PackedScene>(NightIntroScenePath).Instantiate());
        AddChild(GD.Load<PackedScene>(ComputerMarkerScenePath).Instantiate());
        AddChild(GD.Load<PackedScene>(PointsPopupScenePath).Instantiate());
        _dashboard = GetNodeOrNull<Dashboard>("Dashboard");
        _computerMenu = GetNodeOrNull<Control>("Company/Desk/MeshInstance3D/Menu/ComputerMenu");
        _state.Inbox.LoadSchedule(FileAccess.GetFileAsString(MailSchedulePath));
        _sun = GetNode<DirectionalLight3D>("DirectionalLight3D");
        _sunEnergy = _sun.LightEnergy;
        _moon = GetNode<DirectionalLight3D>("MoonLight3D");
        _moonEnergy = _moon.LightEnergy;
        _moonBody = GetNode<Node3D>("Moon");
        _rain = GetNode<Rain>("Rain");
        _rainLook = GetNode<RainLook>("RainLook");
        _rainSound = GetNode<RainSound>("RainSound");
        _lightning = GetNode<Lightning>("Lightning");
        _lightning.Watch(_state.Weather);
        _environment = GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        _dayAmbientEnergy = _environment.AmbientLightEnergy;
        _skyMaterial = (ShaderMaterial)_environment.Sky.SkyMaterial;
        _daySkyTopColor = _skyMaterial.GetShaderParameter("sky_top_color").AsColor();
        _daySkyHorizonColor = _skyMaterial.GetShaderParameter("sky_horizon_color").AsColor();
        _dayGroundHorizonColor = ShaderDefault(GroundHorizonColor);
        _dayGroundBottomColor = ShaderDefault(GroundBottomColor);
        UpdateSun();
        UpdateMoon();
        ShowStateAndPauseIfGameEnded();
        AddMissingStairCollision(this);
    }

    // The imported buildings ship without collision on some "Stairs_*" meshes.
    private static void AddMissingStairCollision(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is MeshInstance3D { Mesh: not null } mesh
                && mesh.Name.ToString().StartsWith("Stairs_")
                && mesh.GetNodeOrNull<StaticBody3D>("StaticBody3D") == null)
            {
                mesh.CreateConvexCollision(); // hull of a staircase = a smooth ramp
            }

            AddMissingStairCollision(child);
        }
    }

    // Debug only: `-- --clock-speed=20` runs the in-game clock (sky, sun, moon) 20x faster.
    // The player and physics keep their normal speed.
    private double _clockSpeed = 1;

    private static double ReadClockSpeed()
    {
        if (!OS.IsDebugBuild())
        {
            return 1;
        }

        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--clock-speed=")
                && double.TryParse(arg["--clock-speed=".Length..], System.Globalization.CultureInfo.InvariantCulture, out double speed)
                && speed > 0)
            {
                return speed;
            }
        }

        return 1;
    }

    public override void _Process(double delta)
    {
        double seconds = delta * _clockSpeed;
        _state.Tick(seconds);
        StartNextNightAtEndOfDay();
        // Incidents only happen at night: from 08:00 they neither start, nor run out, nor cost points.
        if (_state.Status == NightStatus.Running)
        {
            _game.Tick(seconds);
            _state.ServerRoom.Tick(seconds, _state.HourOfDay, _game, _state.SolarPanels.Output(_game.BrokenPanels));
            // After the room tick, so a Recovering Incident sees this frame's heat and server status.
            _game.FinishRecovered(_state.ServerRoom);
            // No random fault while the tutorial holds the night: the player is still learning.
            if (!_state.Tutorial.IsRunning)
            {
                _faultRisk.Tick(seconds, _state.ServerRoom.PowerDraw);
            }
            _nightLog.Sample(_state);
            // The night waits for the tutorial: no spawned Incident until the points popup closes.
            if (!_state.Tutorial.IsRunning)
            {
                _spawner.Tick(seconds);
            }
        }
        _state.DrainSlaOverTime(_game.SlaDrainPerMinute + _state.ServerRoom.SlaDrainPerMinute, seconds);
        UpdateSun();
        UpdateMoon();
        _rain.ShowWeather(_state.Weather);
        _rainSound.ShowWeather(_state.Weather);
        ShowStateAndPauseIfGameEnded();
        ShowDashboard();
    }

    // Main decides when the dashboard is visible: hidden while the desk computer covers the screen.
    private void ShowDashboard()
    {
        if (_dashboard == null)
        {
            return;
        }

        _dashboard.Visible = _computerMenu == null || !_computerMenu.IsVisibleInTree();
        // Only while visible, so a change made at the computer pops once the player walks away.
        if (_dashboard.Visible)
        {
            _dashboard.ShowGame(_game, _state.ServerRoom);
        }
    }

    // One file per night in the user data folder, read later to check the balancing targets.
    private void WriteNightLogOnce()
    {
        bool nightOver = _run.IsNightOver;
        if (_nightLogWritten || !nightOver)
        {
            return;
        }

        _nightLogWritten = true;
        string folder = ProjectSettings.GlobalizePath(NightLogFolder);
        System.IO.Directory.CreateDirectory(folder);
        string file = System.IO.Path.Combine(folder, $"night-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        System.IO.File.WriteAllText(file, _nightLog.ToCsv(_state, _game, _run.IsNightWon));
    }

    private void LaunchDebugIncident()
    {
        Incident incident = (_debugIncidentCount % 7) switch
        {
            0 => new BrokenDisk(_state.Servers),
            1 => new SecurityAttack(_state.Servers),
            2 => new OverheatingServer(randomCause: true),
            3 => new ElectricalFault(),
            4 => new ExpiredCertificate(_state.Certificate),
            5 => new HardwareFailure(_state.Servers),
            _ => new Fire(),
        };
        _debugIncidentCount++;
        _game.Launch(incident);
    }

    // Debug only: fixes every incident as if the player knew each answer. It skips Game.Repair, whose wrong-action
    // rule would make the player busy after the first action that does not fit.
    private void RepairAllIncidents()
    {
        // The certificate fix only counts once it is renewed, like the player's first step.
        _state.Certificate.Renew();
        // Same for the cooling: the AC only restarts once its cause is fixed.
        _game.CoolingFailure?.FixCause();
        foreach (Incident incident in _game.Incidents)
        {
            foreach (PlayerAction action in System.Enum.GetValues<PlayerAction>())
            {
                incident.Repair(_game.Players[0], action);
            }
        }
    }

    private void UpdateSun()
    {
        float rain = _state.Weather.RainIntensity;
        var sun = SunPosition.At(_state.HourOfDay);

        // Very flat light gives stretched, flickering shadows, so keep the beam a bit above the horizon.
        double pitch = sun.IsUp ? Math.Max(sun.ElevationDegrees, SunMinElevationDegrees) : sun.ElevationDegrees;
        _sun.RotationDegrees = new Vector3((float)-pitch, (float)-sun.AzimuthDegrees, 0);

        // Fade in over the first degrees after sunrise (and out before sunset) instead of popping.
        double fade = sun.IsUp ? Math.Clamp(sun.ElevationDegrees / SunFadeDegrees, 0, 1) : 0;
        _sun.LightEnergy = (float)(_sunEnergy * fade) * _rainLook.LightFactor(rain);
        SetShadowStrength(_sun, sun.IsUp, sun.ElevationDegrees);

        // Warm orange near the horizon, neutral white once the sun is high.
        float whiteness = (float)Math.Clamp(sun.ElevationDegrees / SunWhiteFromDegrees, 0, 1);
        _sun.LightColor = SunHorizonColor.Lerp(Colors.White, whiteness);

        // Any sky uniform change rebuilds the sky's radiance cubemap, so the sky only follows the clock in steps.
        if (SkyIsCurrent(rain))
        {
            UpdateAmbient(fade, rain);
            return;
        }

        // Sky: blue by day with an orange horizon while the sun is low, then dusk, indigo and dawn.
        Color dayHorizon = SunHorizonColor.Lerp(_daySkyHorizonColor, whiteness);
        Color nightTop = AtNight(DuskSkyTopColor, NightSkyTopColor, DawnSkyTopColor);
        Color nightHorizon = AtNight(DuskSkyHorizonColor, NightSkyHorizonColor, DawnSkyHorizonColor);
        _skyMaterial.SetShaderParameter(SkyTopColor, _rainLook.Greyed(nightTop.Lerp(_daySkyTopColor, (float)fade), rain));
        _skyMaterial.SetShaderParameter(SkyHorizonColor, _rainLook.Greyed(nightHorizon.Lerp(dayHorizon, (float)fade), rain));

        // The far ground picks up some of the glow, so it melts into the floor instead of drawing a line.
        Color nightGround = nightTop.Lerp(nightHorizon, 0.35f).Darkened(0.25f);
        _skyMaterial.SetShaderParameter(GroundHorizonColor, _rainLook.Greyed(nightGround.Lerp(_dayGroundHorizonColor, (float)fade), rain));
        _skyMaterial.SetShaderParameter(GroundBottomColor, _rainLook.Greyed(nightGround.Darkened(0.5f).Lerp(_dayGroundBottomColor, (float)fade), rain));

        // Sun disk at its real position (not the clamped beam), stars come out as the daylight fades.
        _skyMaterial.SetShaderParameter(SunDirection, SkyDirection(sun.AzimuthDegrees, sun.ElevationDegrees));
        _skyMaterial.SetShaderParameter(SunColor, _sun.LightColor);
        _skyMaterial.SetShaderParameter(SunSizeDegrees, MoonSizeDegrees);
        _skyMaterial.SetShaderParameter(SunVisibility, DiskVisibility(sun.IsUp, sun.ElevationDegrees));
        _skyMaterial.SetShaderParameter(StarVisibility, (1f - (float)fade) * (1f - Twilight()) * NightStars);

        UpdateAmbient(fade, rain);
    }

    private bool SkyIsCurrent(float rain)
    {
        double hour = _state.HourOfDay;
        if (Math.Abs(hour - _skyHour) < SkyStepHours && Math.Abs(rain - _skyRain) < SkyStepRain)
        {
            return true;
        }

        _skyHour = hour;
        _skyRain = rain;
        return false;
    }

    private void UpdateAmbient(double fade, float rain)
    {
        // By day the ambient light comes from the sky. At night it blends to a fixed colour that follows
        // dusk, indigo and dawn instead: dim, but bright enough to see where you are going.
        _environment.AmbientLightColor = AtNight(DuskAmbientColor, NightAmbientColor, DawnAmbientColor);
        _environment.AmbientLightSkyContribution = (float)fade;
        _environment.AmbientLightEnergy = Mathf.Lerp(NightAmbientEnergy, _dayAmbientEnergy, (float)fade) * _rainLook.LightFactor(rain);
    }

    private Color AtNight(Color dusk, Color midnight, Color dawn)
    {
        bool evening = _state.HourOfDay >= 12;
        return midnight.Lerp(evening ? dusk : dawn, Twilight());
    }

    // 1 at sunset and sunrise, 0 once the sun has been gone for TwilightHours.
    private float Twilight()
    {
        double hour = _state.HourOfDay;
        double fromSun = hour >= 12 ? hour - SunsetHour : SunriseHour - hour;
        return Mathf.SmoothStep(0f, 1f, (float)Math.Clamp(1 - fromSun / TwilightHours, 0, 1));
    }

    private Color ShaderDefault(StringName parameter)
    {
        return RenderingServer.ShaderGetParameterDefault(_skyMaterial.Shader.GetRid(), parameter).AsColor();
    }

    // Same axes as the sun. The pitch is always negative, so the moon only ever shines down on the scene.
    private void UpdateMoon()
    {
        float rain = _state.Weather.RainIntensity;
        var moon = MoonPosition.At(_state.HourOfDay);

        double pitch = Math.Max(moon.ElevationDegrees, SunMinElevationDegrees);
        _moon.RotationDegrees = new Vector3((float)-pitch, (float)-moon.AzimuthDegrees, 0);

        double fade = moon.IsUp ? Math.Clamp(moon.ElevationDegrees / SunFadeDegrees, 0, 1) : 0;
        _moon.LightEnergy = (float)(_moonEnergy * fade) * _rainLook.LightFactor(rain);
        SetShadowStrength(_moon, moon.IsUp, moon.ElevationDegrees);

        PlaceMoonBody(moon.IsUp, moon.AzimuthDegrees, moon.ElevationDegrees);
    }

    // The visible moon follows the camera at a fixed distance, so it never gets closer as the player walks
    private void PlaceMoonBody(bool isUp, double azimuthDegrees, double elevationDegrees)
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        _moonBody.Visible = isUp && camera != null;
        if (!_moonBody.Visible)
        {
            return;
        }

        Vector3 direction = SkyDirection(azimuthDegrees, elevationDegrees);
        float diameter = 2f * MoonDistance * Mathf.Tan(Mathf.DegToRad(MoonSizeDegrees) / 2f);
        Basis facingPlayer = Basis.LookingAt(direction, Vector3.Up).Scaled(Vector3.One * diameter);
        _moonBody.GlobalTransform = new Transform3D(facingPlayer, camera!.GlobalPosition + direction * MoonDistance);
    }

    // Direction from the scene towards the sun or moon, using the same axes as the lights
    private static Vector3 SkyDirection(double azimuthDegrees, double elevationDegrees)
    {
        var rotation = new Vector3(Mathf.DegToRad((float)-elevationDegrees), Mathf.DegToRad((float)-azimuthDegrees), 0);
        return Basis.FromEuler(rotation) * Vector3.Back;
    }

    // The sun disk fades over the last degree before they touch the horizon, so they never pop.
    private static float DiskVisibility(bool isUp, double elevationDegrees)
    {
        return isUp ? (float)Math.Clamp(elevationDegrees / DiskFadeDegrees, 0, 1) : 0f;
    }

    // Very flat light makes long, flickering shadows (and below the minimum elevation the beam is clamped,
    // so shadows would point the wrong way). Shadows start just above the minimum and fade in over a few degrees.
    private static void SetShadowStrength(DirectionalLight3D light, bool isUp, double elevationDegrees)
    {
        double strength = isUp ? Math.Clamp((elevationDegrees - SunMinElevationDegrees) / ShadowFadeDegrees, 0, 1) : 0;
        light.ShadowEnabled = strength > 0;
        light.ShadowOpacity = (float)strength;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!OS.IsDebugBuild() || @event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        if (key.Keycode == Key.F2)
        {
            SolarPanel? panel = _state.SolarPanels.MakeOneDirty();
            GD.Print(panel == null ? "Debug: every panel is already dirty." : $"Debug: {panel.Name} is now dirty.");
        }
        else if (key.Keycode == Key.F3)
        {
            _state.Weather.ForceStrike();
        }
        else if (key.Keycode == Key.F4)
        {
            _state.Weather.SkipToNext();
        }
        else if (key.Keycode == Key.F6)
        {
            LaunchDebugIncident();
        }
        else if (key.Keycode == Key.F7)
        {
            RepairAllIncidents();
        }
        else if (key.Keycode == Key.F9 && key.ShiftPressed)
        {
            _state.Tutorial.Skip();
            _state.DrainSla(_state.Sla);
        }
        else if (key.Keycode == Key.F10 && key.ShiftPressed)
        {
            _state.Tutorial.Skip();
            _state.Tick(_state.RealSecondsUntilMorning);
        }

        ShowStateAndPauseIfGameEnded();
    }

    // The night report and night log belong to one night, so a new night starts them over.
    private void StartNextNightAtEndOfDay()
    {
        int night = _run.Night;
        _run.Tick();
        if (_run.Night == night)
        {
            return;
        }

        _nightReport = null;
        _nightLog = new NightLog();
        _nightLogWritten = false;
    }

    private void ShowStateAndPauseIfGameEnded()
    {
        _hud.ShowState(_state, _game, _run.Night);
        WriteNightLogOnce();
        GetTree().Paused = NightEnded();
        ShowNightReport();
    }

    // Shown at 08:00 for a while, and for good once the night is lost.
    private void ShowNightReport()
    {
        if (_run.IsRunWon)
        {
            ShowRunWon();
            return;
        }

        bool nightOver = _run.IsNightOver;
        if (nightOver && _nightReport == null)
        {
            _nightReport = NightReport.Of(_state, _game, _run.IsNightWon);
            _nightReportPanel.ShowReport(_nightReport);
        }

        _nightReportPanel.Visible = _nightReport != null
            && (NightEnded() || _state.RealSecondsSinceNightEnded < NightReportSeconds);
        // A lost night ends the run: its report stays and leads back to the main menu.
        _nightReportPanel.ShowMainMenu(NightEnded());
        if (_nightReportPanel.Visible && NightEnded())
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    // Surviving the last night replaces its report with the end of the run.
    private void ShowRunWon()
    {
        _nightReportPanel.Visible = false;
        if (_runWonPanel.Visible)
        {
            return;
        }

        _runWonPanel.ShowRun(NightPlan.LastNight, _state.Points);
        _runWonPanel.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    // Leaving the run: the next Start loads a fresh Main, so night 1, the starting Points and no upgrades.
    private void GoToMainMenu()
    {
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().ChangeSceneToFile(MainMenuScenePath);
    }

    private bool NightEnded()
    {
        return _run.IsNightLost || _run.IsRunWon;
    }
}
