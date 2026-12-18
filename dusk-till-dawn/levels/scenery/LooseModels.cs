using Godot;

// Company.blend still holds the spare server rooms and the rows of spare models laid out beside the building.
// The player must not see them in the valley, so everything outside the building is switched off.
public partial class LooseModels : Node
{
    [Export] public Node3D Building { get; set; } = null!;

    // The building and its facade, in world coordinates.
    [Export] public Aabb KeepArea { get; set; }

    public override void _Ready()
    {
        foreach (Node child in Building.GetChildren())
        {
            if (child is Node3D model && !Touches(model))
            {
                model.Visible = false;
                model.ProcessMode = ProcessModeEnum.Disabled; // also takes its collision out of the world
            }
        }
    }

    private bool Touches(Node3D node)
    {
        bool inside = node is MeshInstance3D { Mesh: not null } mesh
            ? KeepArea.Intersects((mesh.GlobalTransform * mesh.Mesh.GetAabb()).Grow(0.01f))
            : KeepArea.HasPoint(node.GlobalPosition);
        if (inside)
        {
            return true;
        }

        foreach (Node child in node.GetChildren())
        {
            if (child is Node3D part && Touches(part))
            {
                return true;
            }
        }

        return false;
    }
}
