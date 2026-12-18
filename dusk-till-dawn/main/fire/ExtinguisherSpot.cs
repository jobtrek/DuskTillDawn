using System.Collections.Generic;
using DuskTillDawn.Core;
using Godot;

// The extinguisher on the server room wall. The player picks it up with E, carries it in the right
// hand, walks to the fire and presses E again to put it out. Q hangs it back on its bracket.
public partial class ExtinguisherSpot : InteractionSpot
{
    private const float FireReach = 2.5f;
    // Pulls the held extinguisher towards the camera so it never pokes through a wall.
    private const float HeldZClipScale = 0.4f;

    [Export] public Node3D Extinguisher { get; set; } = null!;
    [Export] public Node3D FireSpot { get; set; } = null!;

    private GpuParticles3D _spray = null!;
    private Node _bracket = null!;
    private Transform3D _onBracket;
    private readonly List<(MeshInstance3D Mesh, int Surface, Material? Original)> _heldMaterials = [];

    public override void _Ready()
    {
        base._Ready();
        _bracket = Extinguisher.GetParent();
        _onBracket = Extinguisher.Transform;

        // The spray comes out of the nozzle, so it travels with the extinguisher into the player's hand.
        _spray = GetNode<GpuParticles3D>("Spray");
        _spray.Reparent(Extinguisher, keepGlobalTransform: false);
    }

    public override void _Process(double delta)
    {
        bool holding = Player.Holding == HeldItem.Extinguisher;
        bool canPickUp = PlayerInRange && Player.Holding == HeldItem.None;
        bool canUse = holding && Game.IsRunning<Fire>() && IsPlayerNearFire();

        Prompt.Visible = canPickUp || canUse;
        // Picking up is not a repair, so it still works while busy; only spraying waits.
        if (canPickUp)
        {
            Prompt.SetText("Press E to pick up the extinguisher");
        }
        else if (canUse)
        {
            ShowUseOrBusy("Press E to use the extinguisher");
        }

        if (Input.IsActionJustPressed(RepairAction))
        {
            if (canPickUp)
            {
                PickUp();
            }
            else if (canUse && !Player.IsBusy)
            {
                UseExtinguisher();
            }
        }
        else if (holding && Input.IsActionJustPressed(DropAction))
        {
            PutBack();
        }
    }

    private void PickUp()
    {
        if (PlayerBody == null || !Player.TryPickUp(HeldItem.Extinguisher))
        {
            return;
        }

        Extinguisher.Reparent(PlayerBody.RightHand, keepGlobalTransform: false);
        Extinguisher.Transform = Transform3D.Identity;
        DrawInFront();
    }

    private void PutBack()
    {
        Player.Drop();
        Extinguisher.Reparent(_bracket, keepGlobalTransform: false);
        Extinguisher.Transform = _onBracket;
        RestoreMaterials();
    }

    private void DrawInFront()
    {
        _heldMaterials.Clear();
        foreach (MeshInstance3D mesh in MeshesOf(Extinguisher))
        {
            for (var i = 0; i < mesh.GetSurfaceOverrideMaterialCount(); i++)
            {
                if (mesh.GetActiveMaterial(i)?.Duplicate() is not BaseMaterial3D held)
                {
                    continue;
                }

                held.UseZClipScale = true;
                held.ZClipScale = HeldZClipScale;
                _heldMaterials.Add((mesh, i, mesh.GetSurfaceOverrideMaterial(i)));
                mesh.SetSurfaceOverrideMaterial(i, held);
            }
        }
    }

    private void RestoreMaterials()
    {
        foreach ((MeshInstance3D mesh, int surface, Material? original) in _heldMaterials)
        {
            mesh.SetSurfaceOverrideMaterial(surface, original);
        }

        _heldMaterials.Clear();
    }


    // this basically walks the node tree, all the childrend and their children and hands it back
    // every MeshInstance3D it finds, one at a time, yield return basically lets callers foreachover over "mesh"
    private static IEnumerable<MeshInstance3D> MeshesOf(Node node)
    {
        if (node is MeshInstance3D mesh)
        {
            yield return mesh;
        }

        foreach (Node child in node.GetChildren())
        {
            foreach (MeshInstance3D childMesh in MeshesOf(child))
            {
                yield return childMesh;
            }
        }
    }

    private bool IsPlayerNearFire()
    {
        if (PlayerBody == null)
        {
            return false;
        }

        Vector3 offset = PlayerBody.GlobalPosition - FireSpot.GlobalPosition;
        offset.Y = 0;
        return offset.Length() <= FireReach;
    }

    // One spray puts out one fire; with several burning, the player has to use it again.
    private void UseExtinguisher()
    {
        _spray.Restart();
        Game.RepairOne(Player, PlayerAction.UseExtinguisher);
    }
}
