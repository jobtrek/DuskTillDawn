using Godot;

// The valley around the building. The player only looks at it: no Incident happens here.
public partial class Scenery : Node3D
{
    // The lamps come on just before the shift starts and go off just before it ends.
    private const double LampsOnHour = 19.5;
    private const double LampsOffHour = 7.5;

    // The car comes out from behind one hill and disappears behind the other.
    private const float HighwayEnd = 245f;
    private const float LaneOffset = 2f;

    [Export(PropertyHint.Range, "0.5,10,0.1")] public double MastBlinkSeconds { get; set; } = 3;
    [Export(PropertyHint.Range, "0.1,5,0.1")] public double MastLitSeconds { get; set; } = 1.2;
    [Export(PropertyHint.Range, "5,40,1")] public float CarSpeed { get; set; } = 20f;
    [Export(PropertyHint.Range, "1,600,1")] public float CarWaitMin { get; set; } = 40f;
    [Export(PropertyHint.Range, "1,600,1")] public float CarWaitMax { get; set; } = 120f;

    private Node3D _lampsOn = null!;
    private Node3D _lampsOff = null!;
    private Node3D _houseLights = null!;
    private Node3D _mastLights = null!;
    private Node3D _car = null!;
    private float _highwayX;
    private float _carDirection;
    private double _carWait;
    private double _blinkTime;

    public override void _Ready()
    {
        _lampsOn = GetNode<Node3D>("LampsOn");
        _lampsOff = GetNode<Node3D>("LampsOff");
        _houseLights = GetNode<Node3D>("Valley/Valley_HouseLights");
        _mastLights = GetNode<Node3D>("Valley/Valley_MastLights");
        _car = GetNode<Node3D>("Car");
        _highwayX = _car.Position.X;
        _carWait = GD.RandRange(CarWaitMin, CarWaitMax);
    }

    public void ShowHour(double hourOfDay)
    {
        bool dark = hourOfDay >= LampsOnHour || hourOfDay < LampsOffHour;
        _lampsOn.Visible = dark;
        _lampsOff.Visible = !dark;
        _houseLights.Visible = dark;
    }

    public override void _Process(double delta)
    {
        _blinkTime = (_blinkTime + delta) % MastBlinkSeconds;
        _mastLights.Visible = _blinkTime < MastLitSeconds;
        MoveCar(delta);
    }

    private void MoveCar(double delta)
    {
        if (!_car.Visible)
        {
            _carWait -= delta;
            if (_carWait <= 0)
            {
                StartCar();
            }

            return;
        }

        _car.Position += new Vector3(0, 0, _carDirection * CarSpeed * (float)delta);
        if (_car.Position.Z * _carDirection > HighwayEnd)
        {
            _car.Visible = false;
            _carWait = GD.RandRange(CarWaitMin, CarWaitMax);
        }
    }

    private void StartCar()
    {
        _carDirection = GD.Randf() < 0.5f ? -1f : 1f;
        // Cars drive on the right. The model faces -Z.
        _car.Position = new Vector3(_highwayX - _carDirection * LaneOffset, _car.Position.Y, -_carDirection * HighwayEnd);
        _car.Rotation = new Vector3(0, _carDirection > 0 ? Mathf.Pi : 0, 0);
        _car.Visible = true;
    }
}
