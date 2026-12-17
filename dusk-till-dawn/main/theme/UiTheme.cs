using Godot;

// Colours a script needs to draw with (bars, graphs, tints, shell text). Everything a node can show by itself
// uses a theme variation instead (context/gui/theme.md).
public static class UiTheme
{
    public static Color LossTint => Color("loss_tint");
    public static Color GainTint => Color("gain_tint");

    public static Color Color(StringName name)
    {
        return ThemeDB.GetProjectTheme().GetColor(name, "Ui");
    }

    public static Color TerminalColor(StringName name)
    {
        return ThemeDB.GetProjectTheme().GetColor(name, "Terminal");
    }
}
