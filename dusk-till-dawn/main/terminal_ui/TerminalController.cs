using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// Shows and hides the Terminal window and sends each typed command to the desk computer's shell session.
public partial class TerminalController : Node
{
    private Game _game = null!;
    private GameState _state = null!;
    private Run _run = null!;
    private TerminalSession _session = null!;
    private TerminalApp _app = null!;

    public override void _Ready()
    {
        // global:: because "Main" alone could resolve to the DuskTillDawn.Main namespace.
        var main = (global::Main)GetTree().CurrentScene;
        _game = main.Game;
        _state = main.State;
        _run = main.Run;
        _session = new TerminalSession(_game, _state.Servers, _game.Players[0]);

        var menu = GetParent<ComputerMenu>();
        _app = menu.GetNode<TerminalApp>("Map/Screen/TerminalApp");
        _app.Hide();
        // Typing a command must not walk the sysadmin away from the desk.
        var player = main.GetNode<Player>("Player");
        _app.VisibilityChanged += () => player.CanMove = !_app.IsVisibleInTree();
        _app.UseHighlighter(new ShellHighlighter(_session.IsServer));
        _session.Cleared += _app.ClearScreen;
        _app.WipeFinished += OnWipeFinished;
        ShowPrompt();
        _app.Print([new("Type help to list the commands.", TerminalTone.Muted)]);

        menu.TerminalPressed += () =>
        {
            ShowBusy();
            _app.Show();
        };
        // Only one app window at a time: the other apps sit in the same spot.
        menu.MailPressed += () => _app.Hide();
        menu.MonitoringPressed += () => _app.Hide();
        menu.AdminPressed += () => _app.Hide();
        menu.BlackjackPressed += () => _app.Hide();
        menu.ShopPressed += () => _app.Hide();
        menu.VisibilityChanged += () =>
        {
            if (!menu.IsVisibleInTree())
            {
                _app.Hide();
            }
        };
        _app.CloseRequested += () => _app.Hide();
        _app.CommandEntered += OnCommandEntered;
    }

    public override void _Process(double delta)
    {
        if (_app.IsVisibleInTree())
        {
            ShowBusy();
        }
    }

    private void OnCommandEntered(string line)
    {
        _app.EchoCommand(line);
        IReadOnlyList<TerminalLine> output = _session.Run(line);
        if (_session.IsWiped)
        {
            _app.PlayWipe(output);
            return;
        }

        _app.Print(output);
        ShowPrompt();
        ShowBusy();
    }

    private void OnWipeFinished()
    {
        _state.WipeEverything();
        if (_run.Phase == GamePhase.Lost)
        {
            return;
        }

        _session.Reinstall();
        _app.ResetAfterWipe();
        _app.Print([new("System reinstalled from backup.", TerminalTone.Muted)]);
        ShowPrompt();
        ShowBusy();
    }

    private void ShowPrompt()
    {
        _app.SetPrompt(_session.ConnectedTo, _session.LastFailed);
    }

    private void ShowBusy()
    {
        _app.ShowBusy(_game.Players[0].BusySecondsLeft);
    }
}
