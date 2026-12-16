using System;
using System.Collections.Generic;
using System.Text;
using DuskTillDawn.Core;
using Godot;

// Colours a command line the way fish does while typing: a known command turns green, an unknown one red,
// and a Server name after ssh lights up once it matches a real Server.
public partial class ShellHighlighter : SyntaxHighlighter
{
    private readonly Func<string, bool> _isServer;

    public ShellHighlighter()
        : this(_ => false)
    {
    }

    public ShellHighlighter(Func<string, bool> isServer)
    {
        _isServer = isServer;
    }

    public override Godot.Collections.Dictionary _GetLineSyntaxHighlighting(int line)
    {
        var regions = new Godot.Collections.Dictionary();
        foreach ((int start, int _, Color color) in Spans(GetTextEdit().GetLine(line)))
        {
            regions[start] = new Godot.Collections.Dictionary { { "color", color } };
        }

        return regions;
    }

    public string ToBbcode(string line)
    {
        var bbcode = new StringBuilder();
        int written = 0;
        foreach ((int start, int length, Color color) in Spans(line))
        {
            bbcode.Append(Escape(line[written..start]));
            bbcode.Append($"[color={Hex(color)}]{Escape(line.Substring(start, length))}[/color]");
            written = start + length;
        }

        bbcode.Append(Escape(line[written..]));
        return bbcode.ToString();
    }

    public static string Hex(Color color)
    {
        return "#" + color.ToHtml(false);
    }

    public static string Escape(string text)
    {
        return text.Replace("[", "[lb]");
    }

    private List<(int Start, int Length, Color Color)> Spans(string line)
    {
        var spans = new List<(int, int, Color)>();
        bool expectCommand = true;
        string command = "";
        int i = 0;
        while (i < line.Length)
        {
            if (line[i] == ' ')
            {
                i++;
                continue;
            }

            int start = i;
            while (i < line.Length && line[i] != ' ')
            {
                i++;
            }

            string word = line[start..i];
            Color color;
            if (expectCommand)
            {
                color = TerminalSession.Commands.Contains(word) ? UiTheme.TerminalColor("good") : UiTheme.TerminalColor("bad");
                // sudo runs the next word as a command, so that word is coloured as one too.
                expectCommand = word == "sudo";
                command = word;
            }
            else if (word.StartsWith('-'))
            {
                color = UiTheme.TerminalColor("option");
            }
            else if (command == "ssh" && _isServer(word))
            {
                color = UiTheme.TerminalColor("host");
            }
            else
            {
                color = UiTheme.TerminalColor("argument");
            }

            spans.Add((start, word.Length, color));
        }

        return spans;
    }
}
