using Godot;

// The lawn: a patch of grass blades that follows the camera (see grass_blades.gdshader).
// Blades only grow where the open sky looks straight down onto the grass, so buildings, floors and
// props keep their own ground clear wherever they are moved. A fixed seed gives the same lawn every night.
public partial class GrassField : MultiMeshInstance3D
{
    [Export] public StaticBody3D Lawn { get; set; } = null!;
    [Export] public float LawnHalfSize { get; set; } = 150f;
    [Export] public float PatchHalfSize { get; set; } = 30f;
    [Export] public int BladesPerSquareMetre { get; set; } = 40;
    [Export] public float MaskCellSize { get; set; } = 0.5f;
    [Export] public int Seed { get; set; } = 7;

    private const float SkyHeight = 100f;
    private const float BladeWidth = 0.035f;
    private const float BladeHeight = 0.3f;

    private static readonly StringName LawnMaskParam = "lawn_mask";
    private static readonly StringName PatchHalfSizeParam = "patch_half_size";
    private static readonly StringName LawnHalfSizeParam = "lawn_half_size";

    public override void _Ready()
    {
        Visible = false;
        CastShadow = ShadowCastingSetting.Off;
        Multimesh = PlantBlades();

        // The patch moves in the shader, so the engine cannot know where it is: never cull it.
        CustomAabb = new Aabb(new Vector3(-LawnHalfSize, -1f, -LawnHalfSize), new Vector3(LawnHalfSize * 2f, 3f, LawnHalfSize * 2f));

        var material = (ShaderMaterial)MaterialOverride;
        material.SetShaderParameter(PatchHalfSizeParam, PatchHalfSize);
        material.SetShaderParameter(LawnHalfSizeParam, LawnHalfSize);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Colliders are only queryable once physics has run, so the mask is made on the first tick.
        SetPhysicsProcess(false);
        ((ShaderMaterial)MaterialOverride).SetShaderParameter(LawnMaskParam, ImageTexture.CreateFromImage(MapOpenLawn()));
        Visible = true;
    }

    private MultiMesh PlantBlades()
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)Seed };
        float span = PatchHalfSize * 2f;
        int count = (int)(span * span * BladesPerSquareMetre);

        var blades = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = BuildBlade(),
            InstanceCount = count,
        };

        for (int i = 0; i < count; i++)
        {
            blades.SetInstanceTransform(i, Transform3D.Identity);
            blades.SetInstanceCustomData(i, new Color(
                rng.RandfRange(-PatchHalfSize, PatchHalfSize),
                rng.RandfRange(-PatchHalfSize, PatchHalfSize),
                rng.Randf(),
                rng.RandfRange(0.6f, 1.4f)));
        }

        return blades;
    }

    // A flat, tapered blade: wide at the root, pointed at the tip. UV.y runs 0 at the root to 1 at the tip.
    private static ArrayMesh BuildBlade()
    {
        Vector3[] vertices =
        [
            new(-BladeWidth / 2f, 0f, 0f),
            new(BladeWidth / 2f, 0f, 0f),
            new(-BladeWidth * 0.35f, BladeHeight * 0.5f, 0f),
            new(BladeWidth * 0.35f, BladeHeight * 0.5f, 0f),
            new(0f, BladeHeight, 0f),
        ];
        Vector2[] uvs = [new(0f, 0f), new(1f, 0f), new(0f, 0.5f), new(1f, 0.5f), new(0.5f, 1f)];
        int[] triangles = [0, 2, 1, 1, 2, 3, 2, 4, 3];

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = triangles;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    // White where the sky sees the lawn, black where something stands on it.
    private Image MapOpenLawn()
    {
        int cells = (int)(LawnHalfSize * 2f / MaskCellSize);
        Image mask = Image.CreateEmpty(cells, cells, false, Image.Format.L8);
        PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;

        for (int x = 0; x < cells; x++)
        {
            for (int z = 0; z < cells; z++)
            {
                var spot = new Vector3(-LawnHalfSize + (x + 0.5f) * MaskCellSize, SkyHeight, -LawnHalfSize + (z + 0.5f) * MaskCellSize);
                Vector3 from = GlobalTransform * spot;
                Vector3 to = from + Vector3.Down * SkyHeight * 2f;
                Godot.Collections.Dictionary hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));
                bool open = hit.Count > 0 && hit["collider"].AsGodotObject() == Lawn;
                mask.SetPixel(x, z, open ? Colors.White : Colors.Black);
            }
        }

        return mask;
    }
}
