using Godot;

public partial class MainMenuApp : Control
{
    [Signal] public delegate void StartPressedEventHandler();

    [Export] public float OpenDuration = 0.45f;
    [Export] public float RevealDuration = 0.6f;

    private Control _panel = null!;
    private BlockReveal _reveal = null!;
    private Tween? _openTween;

    public override void _Ready()
    {
        _panel = GetNode<Control>("%Panel");
        _reveal = GetNode<BlockReveal>("%BlockReveal");

        var start = GetNode<Godot.Button>("%Start");
        UiMotion.AddHover(start);
        start.Pressed += () => EmitSignal(SignalName.StartPressed);

        Callable.From(PlayOpen).CallDeferred();
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayLiftOpen(_panel, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
