using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Shop window: the player spends Points on Counter-upgrades during the Day.
// At night it stays readable but every Buy is greyed out.
public partial class ShopApp : Control
{
    // Both level rows of an upgrade send the same index: the game always sells the next level.
    [Signal] public delegate void BuyPressedEventHandler(int upgradeIndex);
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;
    [Export] public StyleBox ButtonStyle = null!;

    private static readonly Color Faded = new(1f, 1f, 1f, 0.55f);

    private BlockReveal _reveal = null!;
    private Tween? _openTween;
    private Label _points = null!;
    private Label _closed = null!;
    private VBoxContainer _list = null!;
    private readonly List<Godot.Button[]> _buyButtons = [];

    public override void _Ready()
    {
        _reveal = GetNode<BlockReveal>("BlockReveal");
        _points = GetNode<Label>("Body/Content/Header/Points");
        _closed = GetNode<Label>("Body/Content/Header/Closed");
        _list = GetNode<VBoxContainer>("Body/Content/Scroll/List");

        var close = GetNode<Godot.Button>("TitleBar/Close");
        close.Pressed += () => EmitSignal(SignalName.CloseRequested);
        UiMotion.AddHover(close);

        Resized += () => PivotOffset = Size / 2f;
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree())
            {
                PlayOpen();
            }
        };
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (UiMotion.TryConsumeClose(this, @event))
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    public void Build(IReadOnlyList<CounterUpgrade> upgrades)
    {
        for (int index = 0; index < upgrades.Count; index++)
        {
            _list.AddChild(MakeCard(upgrades[index], index));
        }
    }

    public void ShowPoints(int points)
    {
        _points.Text = $"{points} pts";
    }

    public void ShowOpen(bool open)
    {
        _closed.Visible = !open;
    }

    public void ShowLevel(int index, int level, bool bought, bool canBuy)
    {
        Godot.Button button = _buyButtons[index][level - 1];
        button.Text = bought ? "Bought" : "Buy";
        SetEnabled(button, canBuy);
    }

    private VBoxContainer MakeCard(CounterUpgrade upgrade, int index)
    {
        var card = new VBoxContainer();
        card.AddThemeConstantOverride("separation", 6);
        card.AddChild(MakeLabel(upgrade.Name, 14, Colors.White));

        Label lesson = MakeLabel(upgrade.Lesson, 13, Faded);
        lesson.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.AddChild(lesson);

        var buttons = new Godot.Button[CounterUpgrade.MaxLevel];
        for (int level = 1; level <= CounterUpgrade.MaxLevel; level++)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);

            Label text = MakeLabel($"Level {level} · {upgrade.EffectOf(level)} · {upgrade.PriceOf(level)} pts", 14, Colors.White);
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(text);

            Godot.Button buy = MakeBuyButton(index);
            row.AddChild(buy);
            buttons[level - 1] = buy;

            card.AddChild(row);
        }

        _buyButtons.Add(buttons);
        return card;
    }

    private static Label MakeLabel(string text, int fontSize, Color color)
    {
        var label = new Label { Text = text, Modulate = color };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private Godot.Button MakeBuyButton(int index)
    {
        // Wide enough for "Bought", so the row does not jump after a purchase.
        var button = new Godot.Button { Text = "Buy", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(80, 0) };
        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeStyleboxOverride("normal", ButtonStyle);
        button.AddThemeStyleboxOverride("hover", ButtonStyle);
        button.AddThemeStyleboxOverride("pressed", ButtonStyle);
        button.AddThemeStyleboxOverride("disabled", ButtonStyle);
        button.Pressed += () => EmitSignal(SignalName.BuyPressed, index);
        UiMotion.AddHover(button);
        return button;
    }

    private static void SetEnabled(Godot.Button button, bool enabled)
    {
        button.Disabled = !enabled;
        button.Modulate = enabled ? Colors.White : new Color(1f, 1f, 1f, 0.4f);
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayWindowOpen(this, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
