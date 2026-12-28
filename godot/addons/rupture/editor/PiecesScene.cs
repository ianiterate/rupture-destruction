#if TOOLS
using Godot;

namespace Rupture.EditorSide;

/// <summary>The pieces of an object as a scene of their own: a mesh for each, with something solid under it, at real size round where the object's node is.</summary>
static class PiecesScene
{
    /// <summary>Cuts the object as it is set now and packs what it breaks into.</summary>
    /// <param name="one">The object. It stays as it is.</param>
    /// <returns>The scene, or null if it cannot be cut.</returns>
    internal static PackedScene Of(RuptureObject one)
    {
        if (one.Sample() is not { } sample) return null;
        try
        {
            if (sample.Cutting.CutToSave() is not { arrays.Count: > 0 } cut) return null;
            sample.Looks.Materials(out var faces, out var broken);
            var root = new Node3D { Name = one.Name + "Pieces" };
            var place = new Transform3D(new Basis(sample.transform.rotation.G), sample.transform.position.G);
            var within = new Transform3D(one.GlobalBasis.Orthonormalized(), one.GlobalPosition).AffineInverse() * place;
            for (int i = 0; i < cut.arrays.Count; i++)
            {
                Add(root, $"Piece{i + 1}", cut.arrays[i], within, PieceLooks.Wear(cut.arrays[i], faces, broken));
            }

            var scene = new PackedScene();
            var packed = scene.Pack(root);
            root.Free();
            return packed == Error.Ok ? scene : null;
        }
        finally { UnityEngine.Object.DestroyImmediate(sample.gameObject); }
    }

    static void Add(Node3D root, string name, MeshSlicer.Part.Arrays piece, Transform3D within, UnityEngine.Material[] looks)
    {
        // (Round its own middle, so that it can be turned by hand.)
        var middle = piece.Centre;
        for (int i = 0; i < piece.vertices.Length; i++) piece.vertices[i] -= middle;
        var shown = new MeshInstance3D { Name = name, Mesh = Drawn(piece.ToMesh(name), looks), Transform = within.TranslatedLocal(middle.G) };
        root.AddChild(shown);
        shown.Owner = root;
        if (piece.hull.Length < 4) return;
        var body = new StaticBody3D { Name = "Body" };
        shown.AddChild(body);
        body.Owner = root;
        var solid = new CollisionShape3D { Name = "Shape", Shape = new ConvexPolygonShape3D { Points = System.Array.ConvertAll(piece.hull, p => (p - middle).G) } };
        body.AddChild(solid);
        solid.Owner = root;
    }

    static ArrayMesh Drawn(UnityEngine.Mesh mesh, UnityEngine.Material[] looks)
    {
        var drawn = new ArrayMesh { ResourceName = mesh.name };
        for (int sub = 0; sub < looks.Length; sub++)
        {
            int before = drawn.GetSurfaceCount();
            UnityEngine.MeshMaker.Fill(drawn, mesh, sub, false);
            if (drawn.GetSurfaceCount() > before) drawn.SurfaceSetMaterial(before, looks[sub]?.look);
        }

        return drawn;
    }
}
#endif
