using Godot;

public partial class NightIntroApp : CanvasLayer
{
    [Signal] public delegate void OkPressedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;

    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Tween? _openTween;

    public override void _Ready()
    {
        _panel = GetNode<Control>("%Panel");
        _backdrop = GetNode<Control>("%Backdrop");
        _reveal = GetNode<BlockReveal>("%BlockReveal");

        var ok = GetNode<Godot.Button>("%Ok");
        UiMotion.AddHover(ok);
        ok.Pressed += () => EmitSignal(SignalName.OkPressed);

        VisibilityChanged += () =>
        {
            if (Visible)
            {
                Callable.From(PlayOpen).CallDeferred();
            }
        };

        if (Visible)
        {
            Callable.From(PlayOpen).CallDeferred();
        }
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
