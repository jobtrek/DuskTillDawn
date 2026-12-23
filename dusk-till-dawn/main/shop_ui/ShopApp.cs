using System;
using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Shop window: the player spends Points on Server parts Day and night, and on Counter-upgrades during the Day.
// At night the Counter-upgrades stay readable but their Buy is greyed out.
public partial class ShopApp : Control
{
    // Both level rows of an upgrade send the same index: the game always sells the next level.
    [Signal] public delegate void BuyPressedEventHandler(int upgradeIndex);
    // The ServerPart as an int, because a Godot signal cannot carry a game-core enum.
    [Signal] public delegate void OrderPressedEventHandler(int part);
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;

    private BlockReveal _reveal = null!;
    private Tween? _openTween;
    private Label _points = null!;
    private Label _closed = null!;
    private VBoxContainer _list = null!;
    private VBoxContainer _partRows = null!;
    private readonly List<Godot.Button[]> _buyButtons = [];
    private readonly Dictionary<ServerPart, (Label Text, Godot.Button Buy)> _parts = [];

    public override void _Ready()
    {
        _reveal = GetNode<BlockReveal>("BlockReveal");
        _points = GetNode<Label>("Body/Content/Header/Points");
        _closed = GetNode<Label>("Body/Content/Scroll/List/UpgradesHeader/Closed");
        _list = GetNode<VBoxContainer>("Body/Content/Scroll/List/Upgrades");
        _partRows = GetNode<VBoxContainer>("Body/Content/Scroll/List/Parts/Rows");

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

    public void BuildParts(IReadOnlyList<ServerPart> parts)
    {
        foreach (ServerPart part in parts)
        {
            Label text = MakeLabel("", "");
            Godot.Button buy = MakeBuyButton(() => EmitSignal(SignalName.OrderPressed, (int)part));
            _partRows.AddChild(MakeRow(text, buy));
            _parts[part] = (text, buy);
        }
    }

    public void ShowPart(ServerPart part, int inStock, int ordered, bool canOrder)
    {
        (Label text, Godot.Button buy) = _parts[part];
        text.Text = $"{Orders.NameOf(part)} · {Orders.Price} pts · {inStock} in stock · {ordered} ordered";
        SetEnabled(buy, canOrder);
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

    private PanelContainer MakeCard(CounterUpgrade upgrade, int index)
    {
        var frame = new PanelContainer { ThemeTypeVariation = "Card" };
        var card = new VBoxContainer();
        frame.AddChild(card);
        card.AddThemeConstantOverride("separation", 6);
        card.AddChild(MakeLabel(upgrade.Name, "ValueLabel"));

        Label lesson = MakeLabel(upgrade.Lesson, "SoftLabel");
        lesson.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.AddChild(lesson);

        var buttons = new Godot.Button[CounterUpgrade.MaxLevel];
        for (int level = 1; level <= CounterUpgrade.MaxLevel; level++)
        {
            Label text = MakeLabel($"Level {level} · {upgrade.EffectOf(level)} · {upgrade.PriceOf(level)} pts", "");
            Godot.Button buy = MakeBuyButton(() => EmitSignal(SignalName.BuyPressed, index));
            buttons[level - 1] = buy;
            card.AddChild(MakeRow(text, buy));
        }

        _buyButtons.Add(buttons);
        return frame;
    }

    private static HBoxContainer MakeRow(Label text, Godot.Button buy)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(text);
        row.AddChild(buy);
        return row;
    }

    private static Label MakeLabel(string text, StringName variation)
    {
        return new Label { Text = text, ThemeTypeVariation = variation };
    }

    private static Godot.Button MakeBuyButton(Action onPressed)
    {
        // Wide enough for "Bought", so the row does not jump after a purchase.
        var button = new Godot.Button { Text = "Buy", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(96, 0) };
        button.Pressed += onPressed;
        UiMotion.AddHover(button);
        return button;
    }

    private static void SetEnabled(Godot.Button button, bool enabled)
    {
        button.Disabled = !enabled;
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayWindowOpen(this, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
