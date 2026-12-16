using Godot;

// A "Press E to ..." hint at the bottom of the screen. The zone that owns it shows and hides it;
// the prompt only fades in so it never pops abruptly over the world. A text that starts with "Press E to" shows
// the key as a key cap; any other text is a plain notice, because there is nothing to press.
public partial class InteractionPrompt : CanvasLayer
{
    private const string KeyPrefix = "Press E to ";

    [Export] public string Text = "Press E";
    [Export] public float FadeDuration = 0.15f;

    private Control _root = null!;
    private Control _key = null!;
    private Label _label = null!;
    private Tween? _fade;

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        _key = GetNode<Control>("%Key");
        _label = GetNode<Label>("%PromptLabel");
        SetText(Text);
        VisibilityChanged += OnVisibilityChanged;
    }

    public void SetText(string text)
    {
        Text = text;
        _key.Visible = text.StartsWith(KeyPrefix);
        _label.Text = _key.Visible ? char.ToUpperInvariant(text[KeyPrefix.Length]) + text[(KeyPrefix.Length + 1)..] : text;
    }

    private void OnVisibilityChanged()
    {
        if (!Visible)
        {
            return;
        }

        _fade?.Kill();
        _root.Modulate = new Color(1, 1, 1, 0);
        _fade = CreateTween();
        _fade.TweenProperty(_root, "modulate:a", 1f, FadeDuration);
    }
}
