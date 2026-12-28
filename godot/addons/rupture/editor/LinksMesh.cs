#if TOOLS
using System.Collections.Generic;
using Godot;

namespace Rupture.EditorSide;

/// <summary>Which pieces of a cut object touch (a green line from one to the other), and which are fixed (an orange ball), seen through everything.</summary>
sealed class LinksMesh
{
    const float Dot = 0.006f;       // of the object's size

    static readonly Color touching = new(0.25f, 0.95f, 0.35f), standing = new(1f, 0.6f, 0.1f);

    readonly CutPieces cut;
    readonly bool[] held;

    /// <summary>Initializes a new instance of the <see cref="LinksMesh"/> class.</summary>
    /// <param name="cut">The pieces.</param>
    /// <param name="held">Which of them are fixed.</param>
    internal LinksMesh(CutPieces cut, bool[] held)
    {
        this.cut = cut;
        this.held = held;
    }

    /// <summary>The lines and the balls, in the space the pieces are in.</summary>
    internal MeshInstance3D Made()
    {
        var mesh = new ArrayMesh();
        Lines(mesh);
        var balls = new List<Transform3D>();
        var all = new Aabb(cut.arrays[0].Centre.G, Vector3.Zero);
        foreach (var piece in cut.arrays) all = all.Expand(piece.Centre.G);
        float size = Mathf.Max(0.005f, all.Size.Length() * Dot);
        for (int i = 0; i < held.Length; i++) if (held[i]) balls.Add(new Transform3D(Basis.Identity, cut.arrays[i].Centre.G));
        var shown = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (balls.Count == 0) return shown;
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new SphereMesh { Radius = size, Height = size * 2f, RadialSegments = 12, Rings = 6, Material = Look(standing) }, InstanceCount = balls.Count };
        for (int i = 0; i < balls.Count; i++) many.SetInstanceTransform(i, balls[i]);
        shown.AddChild(new MultiMeshInstance3D { Multimesh = many, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return shown;
    }

    void Lines(ArrayMesh into)
    {
        var ends = new List<Vector3>();
        for (int i = 0; i < cut.neighbours.Length; i++)
            foreach (int j in cut.neighbours[i])
                if (j > i) { ends.Add(cut.arrays[i].Centre.G); ends.Add(cut.arrays[j].Centre.G); }
        if (ends.Count == 0) return;
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = ends.ToArray();
        into.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
        into.SurfaceSetMaterial(0, Look(touching));
    }

    static StandardMaterial3D Look(Color tint) => new() { AlbedoColor = tint, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true, RenderPriority = 100 };
}
#endif
