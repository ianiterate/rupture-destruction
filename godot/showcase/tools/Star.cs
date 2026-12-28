using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>The fire at a muzzle: ragged petals round a white core, and a tongue ahead, bright in the middle and gone at their tips.</summary>
static class Star
{
    const int Petals = 9;
    const float Bright = 16f;

    /// <summary>Makes it, about 1 m across, flying along -Z.</summary>
    internal static ArrayMesh Make()
    {
        var (points, colours, corners) = (new List<Vector3>(), new List<Color>(), new List<int>());
        Color core = new(1f, 0.69f, 0.38f), tip = new(0.25f, 0.07f, 0.012f, 0f);
        void Petal(Vector3 way, Vector3 side, float length, float wide)
        {
            int first = points.Count;
            points.AddRange([Vector3.Zero, way * (length * 0.3f) - side * wide, way * length, way * (length * 0.3f) + side * wide]);
            colours.AddRange([core, tip, tip, tip]);
            corners.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }

        for (int i = 0; i < Petals; i++)
        {
            float turn = (i + 0.35f * Mathf.Sin(i * 5f)) * Mathf.Tau / Petals;
            Vector3 way = new(Mathf.Cos(turn), Mathf.Sin(turn), -0.3f), side = new(-Mathf.Sin(turn), Mathf.Cos(turn), 0f);
            Petal(way, side, 0.34f + 0.16f * Mathf.Sin(i * 7.3f + 1f), 0.1f);
        }

        // (The tongue is seen from the side.)
        foreach (var side in new[] { Vector3.Right, Vector3.Up }) Petal(Vector3.Forward, side, 1.3f, 0.13f);
        var all = new Godot.Collections.Array();
        all.Resize((int)Mesh.ArrayType.Max);
        all[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        all[(int)Mesh.ArrayType.Color] = colours.ToArray();
        all[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var made = new ArrayMesh { ResourceName = "Star" };
        made.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all);
        made.SurfaceSetMaterial(0, Fire());
        return made;
    }

    static StandardMaterial3D Fire() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        VertexColorUseAsAlbedo = true,
        AlbedoColor = new Color(Bright, Bright, Bright),
        DisableReceiveShadows = true,
    };
}
