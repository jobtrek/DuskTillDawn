using Godot;

public partial class PointsPopupApp : CanvasLayer
{
    [Signal] public delegate void OkPressedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;

    private Control _root = null!;
    private Control _panel = null!;
    private Control _backdrop = null!;
    private BlockReveal _reveal = null!;
    private Tween? _openTween;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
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
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && UiMotion.TryConsumeClose(_root, @event))
        {
            EmitSignal(SignalName.OkPressed);
        }
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration, _backdrop);
    }
}
