using DuskTillDawn.Core;
using Godot;

// A place in the building the player walks up to and uses with E: a rack, the AC, the solar panels,
// the extinguisher bracket or the computer. While a repair keeps the player Busy, the spot says how long is left.
public abstract partial class InteractionSpot : Node3D
{
    protected const string RepairAction = "repair";
    protected const string DropAction = "drop";
    protected const string OpenMenuAction = "open_menu";

    protected Main Main { get; private set; } = null!;
    protected Game Game { get; private set; } = null!;
    protected InteractionPrompt Prompt { get; private set; } = null!;
    protected bool PlayerInRange { get; private set; }

    // Kept after the player leaves the zone: carrying the extinguisher, they must still be found near the fire.
    protected Player? PlayerBody { get; private set; }

    protected PlayerProfile Player => Game.Players[0];

    protected virtual string? ZonePath => "Zone";
    protected virtual string PromptPath => "InteractionPrompt";

    public override void _Ready()
    {
        Main = (Main)GetTree().CurrentScene;
        Game = Main.Game;
        Prompt = GetNode<InteractionPrompt>(PromptPath);

        if (ZonePath is { } zonePath)
        {
            var zone = GetNode<Area3D>(zonePath);
            zone.BodyEntered += OnBodyEntered;
            zone.BodyExited += OnBodyExited;
        }
    }

    protected virtual void OnPlayerEntered()
    {
    }

    protected virtual void OnPlayerExited()
    {
    }

    protected void ShowUseOrBusy(string useText)
    {
        Prompt.SetText(Player.IsBusy ? BusyText.For(Player.BusySecondsLeft) : useText);
    }

    protected bool UsePressed()
    {
        return !Player.IsBusy && Input.IsActionJustPressed(RepairAction);
    }

    // Zones also overlap the floor, walls and furniture; only the player counts.
    private void OnBodyEntered(Node3D body)
    {
        if (body is Player player)
        {
            PlayerBody = player;
            PlayerInRange = true;
            OnPlayerEntered();
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body is Player)
        {
            PlayerInRange = false;
            OnPlayerExited();
        }
    }
}
