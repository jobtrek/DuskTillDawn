using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// The fire in the server room. While a Fire incident runs, the battery racks burn and smoke rises;
// the A and B models of each flame lean opposite ways, so swapping them makes it flicker.
public partial class FireEffect : Node3D
{
    private const double FlickerSeconds = 0.15;

    [Export] public Node3D[] FlamesA { get; set; } = [];
    [Export] public Node3D[] FlamesB { get; set; } = [];
    [Export] public Node3D[] Fires { get; set; } = [];

    private Game _game = null!;
    private GpuParticles3D _smoke = null!;
    private double _flickerTimer;
    private bool _showA = true;
    private readonly List<GpuParticles3D> _fireParticles = [];
    private bool? _shownBurning;
    private bool _shownA;

    public override void _Ready()
    {
        _game = ((Main)GetTree().CurrentScene).Game;
        _smoke = GetNode<GpuParticles3D>("Smoke");
        foreach (Node3D fire in Fires)
        {
            foreach (Node child in fire.GetChildren())
            {
                if (child is GpuParticles3D particles)
                {
                    _fireParticles.Add(particles);
                }
            }
        }

        ShowFire(burning: false);
    }

    public override void _Process(double delta)
    {
        bool burning = _game.IsRunning<Fire>();
        if (burning)
        {
            _flickerTimer += delta;
            if (_flickerTimer >= FlickerSeconds)
            {
                _flickerTimer = 0;
                _showA = !_showA;
            }
        }

        ShowFire(burning);
    }

    private void ShowFire(bool burning)
    {
        if (burning == _shownBurning && _showA == _shownA)
        {
            return;
        }

        _shownBurning = burning;
        _shownA = _showA;
        foreach (Node3D flame in FlamesA)
        {
            flame.Visible = burning && _showA;
        }

        foreach (Node3D flame in FlamesB)
        {
            flame.Visible = burning && !_showA;
        }

        foreach (Node3D fire in Fires)
        {
            fire.Visible = burning;
        }

        foreach (GpuParticles3D particles in _fireParticles)
        {
            particles.Emitting = burning;
        }

        _smoke.Emitting = burning;
    }
}
