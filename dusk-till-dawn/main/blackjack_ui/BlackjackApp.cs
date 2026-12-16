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
    [Export] public Vector2 CardSize = new(60, 84);
    [Export] public Texture2D Clubs = null!;
    [Export] public Texture2D Diamonds = null!;
    [Export] public Texture2D Hearts = null!;
    [Export] public Texture2D Spades = null!;

    private const string SuitNode = "Suit";
    private const float SuitScale = 3f;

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
        _result = GetNode<Label>("Body/Table/Rows/ResultCard/Result");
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
        _result.ThemeTypeVariation = table.Result switch
        {
            BlackjackResult.Won => "GoodLabel",
            BlackjackResult.Lost => "BadLabel",
            _ => "",
        };
        if (popResult && table.Result != BlackjackResult.None)
        {
            UiMotion.Pop(_result, Colors.White, ResultPopDuration, _pops);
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
            VerticalAlignment = VerticalAlignment.Top,
        };
        Texture2D picture = SuitPicture(card.Suit);
        Vector2 size = picture.GetSize() * SuitScale;
        slot.AddChild(new TextureRect
        {
            Name = SuitNode,
            Texture = picture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = size,
            Position = new Vector2((CardSize.X - size.X) / 2f, CardSize.Y - size.Y - 12f),
            MouseFilter = MouseFilterEnum.Ignore,
        });
        SetFace(slot, card, faceUp);
        return slot;
    }

    private static void SetFace(Label slot, Card card, bool faceUp)
    {
        slot.Text = faceUp ? card.RankText : "";
        slot.GetNode<TextureRect>(SuitNode).Visible = faceUp;
        slot.ThemeTypeVariation = !faceUp ? "PlayingCardBack" : card.IsRed ? "PlayingCardRed" : "PlayingCard";
    }

    private Texture2D SuitPicture(Suit suit)
    {
        return suit switch
        {
            Suit.Clubs => Clubs,
            Suit.Diamonds => Diamonds,
            Suit.Hearts => Hearts,
            _ => Spades,
        };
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
