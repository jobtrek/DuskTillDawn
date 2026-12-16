namespace DuskTillDawn.Core;

// How a shell line reads to the player: a plain answer, a step that worked, a failure, or background noise.
public enum TerminalTone
{
    Plain,
    Success,
    Error,
    Muted,
}

public readonly record struct TerminalLine(string Text, TerminalTone Tone = TerminalTone.Plain);
