using Godot;

// Catppuccin Mocha: the colour scheme of a sysadmin's terminal, prompt and shell highlighting.
public static class Mocha
{
    public static readonly Color Rosewater = new("#f5e0dc");
    public static readonly Color Flamingo = new("#f2cdcd");
    public static readonly Color Mauve = new("#cba6f7");
    public static readonly Color Red = new("#f38ba8");
    public static readonly Color Peach = new("#fab387");
    public static readonly Color Yellow = new("#f9e2af");
    public static readonly Color Green = new("#a6e3a1");
    public static readonly Color Teal = new("#94e2d5");
    public static readonly Color Lavender = new("#b4befe");
    public static readonly Color Text = new("#cdd6f4");
    public static readonly Color Overlay1 = new("#7f849c");
    public static readonly Color Surface1 = new("#45475a");
    public static readonly Color Base = new("#1e1e2e");
    public static readonly Color Crust = new("#11111b");

    public static string Hex(Color color)
    {
        return "#" + color.ToHtml(false);
    }
}
