using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// The shell on the desk computer. The player SSHes into one Server by name, then turns on its traffic filter
// or updates its packages.
public sealed class TerminalSession
{
    private const string FilterCommand = "systemctl traffic_filter";
    private const string UpdateCommand = "apt update";
    private const string DeskHasNoPackages = "E: this is the desk computer, ssh into a Server first";

    // Every command the shell understands; anything else is "command not found".
    public static readonly IReadOnlySet<string> Commands =
        new HashSet<string> { "ssh", "sudo", "systemctl", "apt", "exit", "help", "clear", "rm" };

    // The classic way to delete a whole machine. The shell plays along, and the night is over.
    private static readonly HashSet<string> RootFolders = ["./", ".", "/", "/*", "*"];

    private readonly Game _game;
    private readonly ServerRack _rack;
    private readonly PlayerProfile _player;

    private Server? _server;

    public TerminalSession(Game game, ServerRack rack, PlayerProfile player)
    {
        _game = game;
        _rack = rack;
        _player = player;
    }

    // Lower case, the way the player types it after ssh; null while on the desk computer itself.
    public string? ConnectedTo => _server?.Name.ToLowerInvariant();

    // Like a shell's exit status: the prompt shows whether the last command worked.
    public bool LastFailed { get; private set; }

    // After rm -rf on the root folder there is no shell left to answer.
    public bool IsWiped { get; private set; }

    public event Action? Cleared;

    // A wipe by day costs no SLA, so the machine is reinstalled and ready for the next night.
    public void Reinstall()
    {
        _server = null;
        LastFailed = false;
        IsWiped = false;
    }

    public bool IsServer(string name)
    {
        return _rack.FindByName(name) != null;
    }

    public IReadOnlyList<TerminalLine> Run(string line)
    {
        string input = string.Join(' ', line.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (input.Length == 0 || IsWiped)
        {
            return [];
        }

        if (input == "clear")
        {
            LastFailed = false;
            Cleared?.Invoke();
            return [];
        }

        IReadOnlyList<TerminalLine> output = input switch
        {
            "help" => Help(),
            "exit" => Exit(),
            _ when input.StartsWith("rm ", StringComparison.Ordinal) || input == "rm" => Remove(input),
            _ when input.StartsWith("sudo rm ", StringComparison.Ordinal) => RemoveAsRoot(input["sudo ".Length..]),
            _ when _server == null => RunLocal(input),
            _ => RunOnServer(input),
        };
        LastFailed = output.Count > 0 && output[0].Tone == TerminalTone.Error;
        return output;
    }

    private IReadOnlyList<TerminalLine> RunLocal(string input)
    {
        if (input == UpdateCommand)
        {
            return AptLockDenied();
        }

        if (input == $"sudo {UpdateCommand}")
        {
            return UpdatePackages(null);
        }

        string[] words = input.Split(' ');
        if (words[0] != "ssh")
        {
            return NotFound(words[0]);
        }

        if (words.Length != 2)
        {
            return [new("usage: ssh <server>", TerminalTone.Error)];
        }

        if (_rack.FindByName(words[1]) is not { } server)
        {
            return [new($"ssh: Could not resolve hostname {words[1]}: Name or service not known", TerminalTone.Error)];
        }

        _server = server;
        return
        [
            new($"Connected to {server.Name}.", TerminalTone.Success),
            new($"Linux {ConnectedTo} 6.1.0-28-amd64 #1 SMP Debian 6.1.119-1 x86_64", TerminalTone.Muted),
        ];
    }

    private IReadOnlyList<TerminalLine> RunOnServer(string input)
    {
        if (input == FilterCommand)
        {
            return [new("Failed to start traffic_filter: Access denied (try sudo)", TerminalTone.Error)];
        }

        if (input == UpdateCommand)
        {
            return AptLockDenied();
        }

        if (input == $"sudo {UpdateCommand}")
        {
            return UpdatePackages(_server);
        }

        if (input != $"sudo {FilterCommand}")
        {
            return NotFound(input.Split(' ')[0]);
        }

        if (_player.IsBusy)
        {
            return [new($"System busy, try again in {Math.Ceiling(_player.BusySecondsLeft)} s", TerminalTone.Error)];
        }

        // With no Incident running a useless filter is harmless; during one it costs the player Busy time.
        if (!_game.EnableFirewall(_player, _server!) && _player.IsBusy)
        {
            return [new($"Failed to start traffic_filter: no flood on {ConnectedTo}", TerminalTone.Error)];
        }

        return [new("● traffic_filter.service: active (running)", TerminalTone.Success)];
    }

    // Like the traffic filter: with no Incident running a useless update is harmless; during one it costs Busy time.
    private IReadOnlyList<TerminalLine> UpdatePackages(Server? server)
    {
        if (_player.IsBusy)
        {
            return [new($"System busy, try again in {Math.Ceiling(_player.BusySecondsLeft)} s", TerminalTone.Error)];
        }

        if (!_game.UpdatePackages(_player, server) && _player.IsBusy)
        {
            return server == null
                ? [new(DeskHasNoPackages, TerminalTone.Error)]
                : [new($"E: no vulnerable package on {ConnectedTo}", TerminalTone.Error)];
        }

        return
        [
            new("Hit:1 http://deb.debian.org/debian bookworm InRelease", TerminalTone.Muted),
            new("Reading package lists... Done", TerminalTone.Muted),
            new("All packages are up to date.", TerminalTone.Success),
        ];
    }

    private static IReadOnlyList<TerminalLine> AptLockDenied()
    {
        return [new("E: Could not open lock file /var/lib/apt/lists/lock - open (13: Permission denied)", TerminalTone.Error)];
    }

    private static IReadOnlyList<TerminalLine> Remove(string input)
    {
        string target = input.Length > "rm ".Length ? input.Split(' ')[^1] : "";
        return target.Length == 0
            ? [new("rm: missing operand", TerminalTone.Error)]
            : [new($"rm: cannot remove '{target}': Permission denied", TerminalTone.Error)];
    }

    private IReadOnlyList<TerminalLine> RemoveAsRoot(string rm)
    {
        if (!WipesRoot(rm.Split(' ')[1..]))
        {
            return [new($"rm: cannot remove '{rm.Split(' ')[^1]}': Operation not permitted", TerminalTone.Error)];
        }

        IsWiped = true;
        return WipeLines();
    }

    // Any spelling a player tries works: -rf, -fr, -r -f, -Rf, with or without the root folder after
    // --no-preserve-root. It has to be recursive, or rm would refuse to delete folders.
    private static bool WipesRoot(string[] arguments)
    {
        bool recursive = false;
        bool noPreserveRoot = false;
        var targets = new List<string>();
        foreach (string argument in arguments)
        {
            if (argument == "--no-preserve-root")
            {
                noPreserveRoot = true;
            }
            else if (argument is "--recursive")
            {
                recursive = true;
            }
            else if (argument.StartsWith('-') && !argument.StartsWith("--", StringComparison.Ordinal))
            {
                recursive |= argument.Contains('r') || argument.Contains('R');
            }
            else if (!argument.StartsWith('-'))
            {
                targets.Add(argument);
            }
        }

        bool hitsRoot = targets.Exists(RootFolders.Contains) || (noPreserveRoot && targets.Count == 0);
        return recursive && hitsRoot;
    }

    private static List<TerminalLine> WipeLines()
    {
        string[] folders =
        [
            "bin", "boot", "etc", "etc/nginx", "home/admin", "lib", "opt", "root", "sbin",
            "srv/shop", "usr/bin", "usr/lib", "usr/share", "var/lib/mysql", "var/log",
        ];
        string[] files =
        [
            "bash", "ls", "systemd", "sshd_config", "passwd", "shadow", "libc.so.6",
            "python3", "grub.cfg", "traffic_filter.service", "crontab", "index.php",
        ];

        var lines = new List<TerminalLine>();
        for (int f = 0; f < folders.Length; f++)
        {
            for (int i = 0; i < files.Length; i++)
            {
                lines.Add(new($"removed '/{folders[f]}/{files[i]}'", TerminalTone.Muted));
            }

            lines.Add(new($"removed directory '/{folders[f]}'", TerminalTone.Muted));
            lines.Add(new($"rm: cannot remove '/proc/{1000 + f * 37}/fd': Operation not permitted", TerminalTone.Error));
        }

        lines.Add(new("removed directory '/'", TerminalTone.Error));
        lines.Add(new("bash: /usr/bin/ls: No such file or directory", TerminalTone.Error));
        lines.Add(new("Kernel panic - not syncing: Attempted to kill init! exitcode=0x00007f00", TerminalTone.Error));
        lines.Add(new("---[ end Kernel panic - not syncing ]---", TerminalTone.Error));
        return lines;
    }

    private IReadOnlyList<TerminalLine> Exit()
    {
        if (_server == null)
        {
            return [];
        }

        string name = _server.Name;
        _server = null;
        return [new($"Connection to {name} closed.", TerminalTone.Muted)];
    }

    private static IReadOnlyList<TerminalLine> Help()
    {
        return
        [
            new("Fix a Server over SSH:"),
            new($"  1. {"ssh <server>",-32}connect (e.g. ssh web-01)"),
            new($"  2. {"sudo " + FilterCommand,-32}block the flood"),
            new($"     {"sudo " + UpdateCommand,-32}patch its packages"),
            new($"     {"exit",-32}leave the Server", TerminalTone.Muted),
            new($"     {"clear",-32}clear the screen (Ctrl+L)", TerminalTone.Muted),
        ];
    }

    private static IReadOnlyList<TerminalLine> NotFound(string command)
    {
        return [new($"fish: Unknown command: {command}", TerminalTone.Error)];
    }
}
