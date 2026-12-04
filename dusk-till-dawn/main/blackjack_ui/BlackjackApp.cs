using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Blackjack window (docs/game-v1.md section 10). The dealer's second card stays face down
// until the player stands, busts or reaches 21.
public partial class BlackjackApp : Control
{
    [Signal] public delegate void DealPressedEventHandler();
    [Signal] public delegate void HitPressedEventHandler();
    [Signal] public delegate void StandPressedEventHandler();
    [Signal] public delegate void CloseRequestedEventHandler();
    [Signal] public delegate void HandShownEventHandler();

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;
    [Export] public float CardDealDuration = 0.25f;
    [Export] public float CardFlipDuration = 0.12f;
    [Export] public float ResultPopDuration = 0.35f;
    [Export] public Vector2 CardSize = new(52, 72);
    [Export] public Color CardFace = new(0.96f, 0.95f, 0.91f);
    [Export] public Color CardBack = new(0.32f, 0.47f, 0.75f);
    [Export] public Color RedSuit = new(0.85f, 0.15f, 0.2f);
    [Export] public Color BlackSuit = new(0.1f, 0.1f, 0.14f);

    private static readonly Color Ink = new(0.06f, 0.06f, 0.08f);

    private BlockReveal _reveal = null!;
    private Tween? _openTween;
    private Label _handsLeft = null!;
    private Label _dealerHand = null!;
    private Label _playerHand = null!;
    private Label _result = null!;
    private HBoxContainer _dealerRow = null!;
    private HBoxContainer _playerRow = null!;
    private Godot.Button _deal = null!;
    private Godot.Button _hit = null!;
    private Godot.Button _stand = null!;
    private Tween? _cardTween;
    private bool _holeHidden;
    private readonly Dictionary<Control, Tween> _pops = [];

    public override void _Ready()
    {
        _reveal = GetNode<BlockReveal>("BlockReveal");
        _handsLeft = GetNode<Label>("Body/Table/Rows/HandsLeft");
        _dealerHand = GetNode<Label>("Body/Table/Rows/DealerHand");
        _playerHand = GetNode<Label>("Body/Table/Rows/PlayerHand");
        _result = GetNode<Label>("Body/Table/Rows/Result");
        _dealerRow = GetNode<HBoxContainer>("Body/Table/Rows/DealerCards");
        _playerRow = GetNode<HBoxContainer>("Body/Table/Rows/PlayerCards");

        var close = GetNode<Godot.Button>("TitleBar/Close");
        close.Pressed += () => EmitSignal(SignalName.CloseRequested);
        UiMotion.AddHover(close);

        _deal = WireAction("Deal", SignalName.DealPressed);
        _hit = WireAction("Hit", SignalName.HitPressed);
        _stand = WireAction("Stand", SignalName.StandPressed);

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

    // animate: cards new since the last call are dealt in one by one, and the hole card flips,
    // before the totals and the result change. Without it the table is redrawn at once.
    public void ShowTable(BlackjackTable table, bool animate = false)
    {
        _cardTween?.Kill();
        // The hole card: only the first dealer card is known while the player decides.
        bool hideHole = table.Round == BlackjackRound.PlayerTurn;

        if (!animate)
        {
            RebuildRow(_playerRow, table.PlayerCards, hideFrom: int.MaxValue);
            RebuildRow(_dealerRow, table.DealerCards, hideFrom: hideHole ? 1 : int.MaxValue);
            _holeHidden = hideHole;
            ShowStatus(table, popResult: false);
            return;
        }

        SetEnabled(_deal, false);
        SetEnabled(_hit, false);
        SetEnabled(_stand, false);
        _cardTween = CreateTween();

        for (int i = _playerRow.GetChildCount(); i < table.PlayerCards.Count; i++)
        {
            DealIn(_playerRow, table.PlayerCards[i]);
        }

        if (_holeHidden && !hideHole)
        {
            Flip(_dealerRow.GetChild<Label>(1), table.DealerCards[1]);
        }

        for (int i = _dealerRow.GetChildCount(); i < table.DealerCards.Count; i++)
        {
            DealIn(_dealerRow, table.DealerCards[i]);
        }

        _holeHidden = hideHole;
        _cardTween.TweenCallback(Callable.From(() =>
        {
            ShowStatus(table, popResult: true);
            EmitSignal(SignalName.HandShown);
        }));
    }

    private void ShowStatus(BlackjackTable table, bool popResult)
    {
        _handsLeft.Text = $"Stake: {BlackjackTable.StakePoints} points per hand";
        bool dealt = table.Round != BlackjackRound.Waiting;
        bool playing = table.Round == BlackjackRound.PlayerTurn;

        _playerHand.Text = dealt ? $"You: {table.PlayerTotal}" : "You";
        _dealerHand.Text = !dealt ? "Dealer"
            : playing ? $"Dealer: {BlackjackTable.Total([table.DealerCards[0]])} + ?"
            : $"Dealer: {table.DealerTotal}";
        _result.Text = table.Result switch
        {
            BlackjackResult.Won => $"You win: +{BlackjackTable.StakePoints} points",
            BlackjackResult.Lost when table.PlayerTotal > BlackjackTable.Best => $"Bust: -{BlackjackTable.StakePoints} points",
            BlackjackResult.Lost => $"The dealer wins: -{BlackjackTable.StakePoints} points",
            BlackjackResult.Push => "Push: no points",
            _ when playing => "Hit or stand?",
            _ => $"Win +{BlackjackTable.StakePoints} or lose -{BlackjackTable.StakePoints} points",
        };
        Color tint = table.Result switch
        {
            BlackjackResult.Won => UiMotion.GainTint,
            BlackjackResult.Lost => UiMotion.LossTint,
            _ => Colors.White,
        };
        _result.SelfModulate = tint;
        if (popResult && table.Result != BlackjackResult.None)
        {
            UiMotion.Pop(_result, tint, ResultPopDuration, _pops);
        }

        SetEnabled(_deal, table.CanDeal);
        SetEnabled(_hit, playing);
        SetEnabled(_stand, playing);
    }

    private void DealIn(HBoxContainer row, Card card)
    {
        Label slot = MakeSlot(card, faceUp: true);
        slot.Scale = Vector2.Zero;
        slot.Modulate = Colors.Transparent;
        row.AddChild(slot);

        _cardTween!.TweenProperty(slot, "scale", Vector2.One, CardDealDuration)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _cardTween.Parallel().TweenProperty(slot, "modulate", Colors.White, CardDealDuration * 0.6f);
    }

    private void Flip(Label slot, Card card)
    {
        _cardTween!.TweenProperty(slot, "scale:x", 0f, CardFlipDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _cardTween.TweenCallback(Callable.From(() => SetFace(slot, card, faceUp: true)));
        _cardTween.TweenProperty(slot, "scale:x", 1f, CardFlipDuration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    private Godot.Button WireAction(string name, StringName signal)
    {
        var button = GetNode<Godot.Button>($"Body/Table/Rows/Actions/{name}");
        button.Pressed += () => EmitSignal(signal);
        UiMotion.AddHover(button);
        return button;
    }

    private void RebuildRow(HBoxContainer row, IReadOnlyList<Card> cards, int hideFrom)
    {
        foreach (Node old in row.GetChildren())
        {
            row.RemoveChild(old);
            old.QueueFree();
        }

        for (int i = 0; i < cards.Count; i++)
        {
            row.AddChild(MakeSlot(cards[i], faceUp: i < hideFrom));
        }
    }

    private Label MakeSlot(Card card, bool faceUp)
    {
        var slot = new Label
        {
            CustomMinimumSize = CardSize,
            PivotOffset = CardSize / 2f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        slot.AddThemeFontSizeOverride("font_size", 14);
        SetFace(slot, card, faceUp);
        return slot;
    }

    private void SetFace(Label slot, Card card, bool faceUp)
    {
        slot.Text = faceUp ? CardText(card) : "";
        slot.AddThemeColorOverride("font_color", card.IsRed ? RedSuit : BlackSuit);
        slot.AddThemeStyleboxOverride("normal", CardStyle(faceUp ? CardFace : CardBack));
    }

    private static string CardText(Card card)
    {
        string suit = card.Suit switch
        {
            Suit.Clubs => "♣",
            Suit.Diamonds => "♦",
            Suit.Hearts => "♥",
            _ => "♠",
        };
        return $"{card.RankText}{suit}";
    }

    private static StyleBoxFlat CardStyle(Color face)
    {
        return new StyleBoxFlat
        {
            BgColor = face,
            BorderColor = Ink,
            BorderWidthLeft = 3,
            BorderWidthTop = 3,
            BorderWidthRight = 3,
            BorderWidthBottom = 3,
        };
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
