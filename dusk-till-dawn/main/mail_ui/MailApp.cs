using System.Collections.Generic;
using Godot;
using DuskTillDawn.Core;

namespace DuskTillDawn.Main.MailUi;

/// <summary>
/// Mail window shown inside the desk computer screen (spec: docs/specs/mail_app_spec.md).
/// Inbox on the left (40 %), reading pane on the right (60 %).
///
/// The UI only shows mails and emits signals. <see cref="MailController"/> owns the data
/// and decides what a report means, then calls <see cref="SetMails"/> / <see cref="ShowReportResult"/>.
/// </summary>
public partial class MailApp : Control
{
    [Signal] public delegate void MailOpenedEventHandler(int id);
    [Signal] public delegate void ReportPressedEventHandler(int id);
    [Signal] public delegate void CloseRequestedEventHandler();

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;

    private VBoxContainer _rows = null!;
    private Control _reader = null!;
    private Label _empty = null!;
    private Label _from = null!;
    private Label _subject = null!;
    private Label _date = null!;
    private Label _body = null!;
    private Label _result = null!;
    private Label _title = null!;
    private Godot.Button _report = null!;
    private BlockReveal _reveal = null!;
    private Tween? _openTween;

    private Mail? _selected;
    // Mail id → was the report right, and the points it earned or cost. Kept by the UI so the button stays disabled.
    private readonly Dictionary<int, (bool Correct, int Points)> _reports = new();

    public override void _Ready()
    {
        _rows = GetNode<VBoxContainer>("Body/Inbox/Rows");
        _reader = GetNode<Control>("Body/Reader/Mail");
        _empty = GetNode<Label>("Body/Reader/Empty");
        _from = GetNode<Label>("Body/Reader/Mail/From");
        _subject = GetNode<Label>("Body/Reader/Mail/Subject");
        _date = GetNode<Label>("Body/Reader/Mail/Date");
        _body = GetNode<Label>("Body/Reader/Mail/BodyText");
        _result = GetNode<Label>("Body/Reader/Mail/Footer/Result");
        _report = GetNode<Godot.Button>("Body/Reader/Mail/Footer/Report");
        _reveal = GetNode<BlockReveal>("BlockReveal");
        _title = GetNode<Label>("TitleBar/Title");

        var close = GetNode<Godot.Button>("TitleBar/Close");
        close.Pressed += () => EmitSignal(SignalName.CloseRequested);
        UiMotion.AddHover(close);

        _report.Pressed += OnReportPressed;
        UiMotion.AddHover(_report);

        ShowReader(null);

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

    /// <summary>Rebuilds the inbox. Mails should already be sorted newest first.</summary>
    public void SetMails(IEnumerable<Mail> mails)
    {
        foreach (var child in _rows.GetChildren())
        {
            child.QueueFree();
        }

        foreach (var mail in mails)
        {
            _rows.AddChild(MakeRow(mail));
        }
    }

    // Last night's mails leave the inbox, so the open one closes. The reports stay: an Order mail can outlive
    // its night and must not be reported twice.
    public void ClearNight()
    {
        _selected = null;
        ShowReader(null);
    }

    public void SetCount(int total, int unread)
    {
        _title.Text = $"Mail ({unread} unread / {total})";
    }

    /// <summary>Called by the game after a ReportPressed, with whether the mail really was phishing.</summary>
    public void ShowReportResult(int id, bool correct, int points)
    {
        _reports[id] = (correct, points);
        if (_selected?.Id == id)
        {
            ShowReader(_selected);
        }
    }

    // Two lines like a real inbox: who sent it, then what it is about. Read mails fade to the soft ink.
    private Godot.Button MakeRow(Mail mail)
    {
        var row = new Godot.Button
        {
            CustomMinimumSize = new Vector2(0, 54),
            FocusMode = FocusModeEnum.None,
            ClipContents = true,
            ThemeTypeVariation = _selected?.Id == mail.Id ? "MailRowSelected" : "MailRow",
        };
        row.Pressed += () => Select(mail);

        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", -2);
        row.AddChild(lines);
        lines.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        lines.OffsetLeft = 12;
        lines.OffsetRight = -12;

        lines.AddChild(MakeLabel(mail.IsRead ? mail.From : $"{mail.From} · new", "SoftLabel"));
        lines.AddChild(MakeLabel(mail.Subject, mail.IsRead ? "SoftLabel" : ""));
        return row;
    }

    private static Label MakeLabel(string text, StringName variation)
    {
        return new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private void Select(Mail mail)
    {
        _selected = mail;
        ShowReader(mail);
        // The game marks it read and calls SetMails again, which redraws the selection.
        EmitSignal(SignalName.MailOpened, mail.Id);
    }

    private void ShowReader(Mail? mail)
    {
        _empty.Visible = mail == null;
        _reader.Visible = mail != null;
        if (mail == null)
        {
            return;
        }

        _from.Text = $"From: {mail.From}";
        _subject.Text = mail.Subject;
        _date.Text = mail.ArrivedAt.ToString("HH:mm");
        _body.Text = mail.Body;

        bool reported = _reports.TryGetValue(mail.Id, out var report);
        bool correct = report.Correct;
        _report.Disabled = reported;
        _result.Text = !reported ? "" : $"{(correct ? "Reported" : "Not phishing")}{PointsText(report.Points)}";
        _result.ThemeTypeVariation = correct ? "GoodLabel" : "BadLabel";
    }

    private static string PointsText(int points)
    {
        return points switch
        {
            > 0 => $" +{points}",
            < 0 => $" {points}",
            _ => "",
        };
    }

    private void OnReportPressed()
    {
        if (_selected == null || _reports.ContainsKey(_selected.Id))
        {
            return;
        }
        _report.Disabled = true;
        EmitSignal(SignalName.ReportPressed, _selected.Id);
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayWindowOpen(this, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
