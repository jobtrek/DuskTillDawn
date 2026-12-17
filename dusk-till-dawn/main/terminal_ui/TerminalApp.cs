using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Terminal window on the desk computer: the player types shell commands, the game answers them.
// Fixes a DDoS by SSHing into the flooded Server and turning on its traffic filter.
// Styled like a sysadmin's own setup: a warm dark palette, a two-line starship prompt, fish highlighting.
public partial class TerminalApp : Control
{
    // A real terminal keeps a long scrollback; this one keeps enough to reread the last commands.
    private const int MaxLines = 200;

    [Signal] public delegate void CommandEnteredEventHandler(string line);
    [Signal] public delegate void CloseRequestedEventHandler();
    // The wipe animation is over: the trigger ends the night.
    [Signal] public delegate void WipeFinishedEventHandler();

    [Export] public float WipeLineInterval = 0.012f;
    [Export] public float WipePanicHold = 1.5f;

    [Export] public float OpenDuration = 0.25f;
    [Export] public float RevealDuration = 0.5f;

    private readonly List<string> _lines = [];
    private readonly List<string> _history = [];
    private int _historyIndex;
    private ShellHighlighter _highlighter = new();
    private BlockReveal _reveal = null!;
    private Tween? _openTween;
    private RichTextLabel _output = null!;
    private RichTextLabel _promptInfo = null!;
    private Label _promptSymbol = null!;
    private Label _tab = null!;
    private TextEdit _input = null!;
    private Label _busy = null!;
    private bool _wiping;

    public override void _Ready()
    {
        _reveal = GetNode<BlockReveal>("BlockReveal");
        _output = GetNode<RichTextLabel>("Body/Lines/Output");
        _promptInfo = GetNode<RichTextLabel>("Body/Lines/PromptInfo");
        _promptSymbol = GetNode<Label>("Body/Lines/InputLine/Symbol");
        _input = GetNode<TextEdit>("Body/Lines/InputLine/Input");
        _tab = GetNode<Label>("TitleBar/Tabs/Tab");
        _busy = GetNode<Label>("Body/Lines/Busy");

        var close = GetNode<Godot.Button>("TitleBar/Close");
        close.Pressed += () =>
        {
            if (!_wiping)
            {
                EmitSignal(SignalName.CloseRequested);
            }
        };
        UiMotion.AddHover(close);

        _input.GuiInput += OnInputKey;

        Resized += () => PivotOffset = Size / 2f;
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree())
            {
                PlayOpen();
                _input.CallDeferred(Control.MethodName.GrabFocus);
            }
        };
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (UiMotion.TryConsumeClose(this, @event) && !_wiping)
        {
            EmitSignal(SignalName.CloseRequested);
        }
    }

    public void UseHighlighter(ShellHighlighter highlighter)
    {
        _highlighter = highlighter;
        _input.SyntaxHighlighter = highlighter;
    }

    // The prompt scrolls up with the command, like in a real terminal.
    public void EchoCommand(string line)
    {
        AddLines([_promptInfo.Text, $"[b][color={SymbolColor()}]$[/color][/b] {_highlighter.ToBbcode(line)}"]);
    }

    public void Print(IReadOnlyList<TerminalLine> lines)
    {
        var bbcode = new List<string>();
        foreach (TerminalLine line in lines)
        {
            bbcode.Add($"[color={ShellHighlighter.Hex(ToneColor(line.Tone))}]{ShellHighlighter.Escape(line.Text)}[/color]");
        }

        AddLines(bbcode);
    }

    // Starship's two-line prompt: where you are, then a $ that turns red when the last command failed.
    public void SetPrompt(string? server, bool lastFailed)
    {
        string host = server ?? "desk";
        string via = server == null ? "" : $" [color={ShellHighlighter.Hex(UiTheme.TerminalColor("muted"))}]via[/color] [b][color={ShellHighlighter.Hex(UiTheme.TerminalColor("option"))}]ssh[/color][/b]";
        _promptInfo.Text = $"[b][color={ShellHighlighter.Hex(UiTheme.TerminalColor("path"))}]~[/color][/b] [color={ShellHighlighter.Hex(UiTheme.TerminalColor("muted"))}]on[/color] "
            + $"[b][color={ShellHighlighter.Hex(UiTheme.TerminalColor("host"))}]{host}[/color][/b]{via}";
        _promptSymbol.ThemeTypeVariation = lastFailed ? "TerminalSymbolFailed" : "TerminalSymbol";
        _tab.Text = server == null ? " 1  sysadmin@desk " : $" 1  admin@{server} ";
    }

    public void ClearScreen()
    {
        _lines.Clear();
        _output.Text = "";
    }

    // rm -rf on the root folder: the deleted files scroll past faster than anyone can read, the screen flickers,
    // then the kernel panics.
    public void PlayWipe(IReadOnlyList<TerminalLine> lines)
    {
        _wiping = true;
        _input.Editable = false;
        GetNode<Control>("Body/Lines/InputLine").Visible = false;
        _promptInfo.Visible = false;
        _busy.Visible = false;

        Tween tween = CreateTween();
        for (int i = 0; i < lines.Count; i++)
        {
            TerminalLine line = lines[i];
            Color flicker = i % 6 < 3 ? Colors.White : new Color(1f, 0.55f, 0.6f);
            tween.TweenCallback(Callable.From(() =>
            {
                Print([line]);
                _output.Modulate = flicker;
            }));
            tween.TweenInterval(WipeLineInterval);
        }

        tween.TweenCallback(Callable.From(() => _output.Modulate = Colors.White));
        tween.TweenInterval(WipePanicHold);
        tween.TweenCallback(Callable.From(() => EmitSignal(SignalName.WipeFinished)));
    }

    public void ResetAfterWipe()
    {
        _wiping = false;
        GetNode<Control>("Body/Lines/InputLine").Visible = true;
        _promptInfo.Visible = true;
        ClearScreen();
    }

    // A wrong guess costs the sysadmin time: the shell stops taking commands until it runs out.
    public void ShowBusy(double secondsLeft)
    {
        if (_wiping)
        {
            return;
        }

        bool busy = secondsLeft > 0;
        _busy.Visible = busy;
        if (busy)
        {
            _busy.Text = BusyText.For(secondsLeft);
        }

        _input.Editable = !busy;
        _input.Modulate = busy ? new Color(1f, 1f, 1f, 0.4f) : Colors.White;
        if (!busy && IsVisibleInTree() && !_input.HasFocus())
        {
            _input.GrabFocus();
        }
    }

    private void OnInputKey(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            _input.AcceptEvent();
            if (!_wiping)
            {
                EmitSignal(SignalName.CloseRequested);
            }

            return;
        }

        if (@event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        if (key.Keycode == Key.L && key.CtrlPressed)
        {
            _input.AcceptEvent();
            EmitSignal(SignalName.CommandEntered, "clear");
        }
        else if (key.Keycode is Key.Enter or Key.KpEnter)
        {
            _input.AcceptEvent();
            Submit();
        }
        else if (key.Keycode == Key.Up)
        {
            _input.AcceptEvent();
            Recall(_historyIndex - 1);
        }
        else if (key.Keycode == Key.Down)
        {
            _input.AcceptEvent();
            Recall(_historyIndex + 1);
        }
    }

    private void Submit()
    {
        string line = _input.Text.Replace("\n", " ");
        _input.Text = "";
        if (line.Trim().Length > 0)
        {
            _history.Add(line);
        }

        _historyIndex = _history.Count;
        EmitSignal(SignalName.CommandEntered, line);
    }

    // Up and Down walk through the commands already typed, like any shell.
    private void Recall(int index)
    {
        _historyIndex = Mathf.Clamp(index, 0, _history.Count);
        _input.Text = _historyIndex < _history.Count ? _history[_historyIndex] : "";
        _input.SetCaretColumn(_input.GetLine(0).Length);
    }

    private void AddLines(IReadOnlyList<string> lines)
    {
        _lines.AddRange(lines);
        if (_lines.Count > MaxLines)
        {
            _lines.RemoveRange(0, _lines.Count - MaxLines);
        }

        _output.Text = string.Join("\n", _lines);
    }

    private string SymbolColor()
    {
        Color color = _promptSymbol.GetThemeColor("font_color");
        return ShellHighlighter.Hex(color);
    }

    private static Color ToneColor(TerminalTone tone)
    {
        return tone switch
        {
            TerminalTone.Success => UiTheme.TerminalColor("good"),
            TerminalTone.Error => UiTheme.TerminalColor("bad"),
            TerminalTone.Muted => UiTheme.TerminalColor("muted"),
            _ => UiTheme.TerminalColor("text"),
        };
    }

    private void PlayOpen()
    {
        _openTween = UiMotion.PlayWindowOpen(this, _reveal, _openTween, OpenDuration, RevealDuration);
    }
}
