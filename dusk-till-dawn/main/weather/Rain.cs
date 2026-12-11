using DuskTillDawn.Core;
using Godot;

// The rain only exists around the player: a 30 x 30 m box of drops that travels with the camera.
// Drops vanish on the first surface they hit, so the roof keeps them out of the building.
public partial class Rain : GpuParticles3D
{
    private const float HeightAboveCamera = 15f;

    // The rain blends out slowly and never reaches exactly zero, so below this it counts as stopped.
    private const float NoRainBelow = 0.01f;

    // A bit wider than the rain box, from just above where drops spawn down to where they die.
    private static readonly Vector3 SurfaceBoxSize = new(32f, 40f, 32f);
    private const float SurfaceBoxCentreBelow = 15f;

    private GpuParticlesCollisionHeightField3D _surfaces = null!;

    public override void _Ready()
    {
        ((ParticleProcessMaterial)ProcessMaterial).CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact;

        _surfaces = new GpuParticlesCollisionHeightField3D
        {
            Size = SurfaceBoxSize,
            Position = Vector3.Down * SurfaceBoxCentreBelow,
            Resolution = GpuParticlesCollisionHeightField3D.ResolutionEnum.Resolution512,
            Visible = false,
        };
        AddChild(_surfaces);
    }

    public void ShowWeather(WeatherSystem weather)
    {
        AmountRatio = weather.RainIntensity;
        Emitting = weather.RainIntensity >= NoRainBelow;
        _surfaces.Visible = Emitting;
    }

    public override void _Process(double delta)
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        if (camera == null)
        {
            return;
        }

        GlobalPosition = camera.GlobalPosition + Vector3.Up * HeightAboveCamera;
    }
}
