using System.Runtime.CompilerServices;
using Godot;

namespace UnityEngine;

/// <summary>
/// One mesh of a body of the game's own as the shared code sees it. The game goes on drawing it with its own node; once it is
/// dented, that node shows the dented mesh, with the looks it has.
/// </summary>
sealed class NodeRenderer : MeshRenderer
{
    /// <summary>The most points a mesh may have to be read.</summary>
    internal const int MostPoints = 40000;       // (reading more would be felt)

    // (Many cars of one model are read once.)
    static readonly ConditionalWeakTable<Godot.Mesh, Mesh> known = new();

    Godot.Mesh first, last;     // what its node showed at first, and what it shows as far as is known here
    Mesh own, shown;            // the first of them as the shared code reads it, and what it wants to be shown
    MeshFilter filter;
    int changes;

    /// <summary>The node that draws it.</summary>
    internal MeshInstance3D Node { get; private set; }

    /// <summary>Whether its node is in the scene and shows what is known here. (The game may have given it another mesh.)</summary>
    internal bool Lives => GodotObject.IsInstanceValid(Node) && Node.IsInsideTree() && ReferenceEquals(Node.Mesh, last);

    /// <summary>Whether a node shows something that can bear marks and dents: a mesh of triangles that no skeleton moves.</summary>
    internal static bool Fits(MeshInstance3D node)
    {
        if (node.Mesh is not { } mesh || mesh is PointMesh or ImmediateMesh || node.Skin is not null || mesh.GetSurfaceCount() == 0) return false;
        if (mesh is not ArrayMesh made) return true;
        if (made.GetBlendShapeCount() > 0) return false;
        for (int i = 0; i < made.GetSurfaceCount(); i++) if (made.SurfaceGetPrimitiveType(i) != Godot.Mesh.PrimitiveType.Triangles) return false;
        return true;
    }

    /// <summary>Whether a node shows something that dents: one that fits and is small enough to be read.</summary>
    internal static bool Dents(MeshInstance3D node) => Fits(node) && PointsOf(node.Mesh) <= MostPoints;

    internal void Take(MeshInstance3D node)
    {
        Node = node;
        first = last = node.Mesh;
        own = shown = known.GetValue(first, Read);
        changes = own.Changes;
        filter = gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = own;
    }

    static Mesh Read(Godot.Mesh mesh)
    {
        if (PointsOf(mesh) <= MostPoints) return MeshReader.Read(mesh, mesh.ResourceName);
        var box = mesh.GetAabb();
        return new Mesh { name = mesh.ResourceName, isReadable = false, bounds = new Bounds(Vector3.From(box.GetCenter()), Vector3.From(box.Size)) };
    }

    // (One of Godot's own simple shapes is small enough.)
    static int PointsOf(Godot.Mesh mesh)
    {
        int points = 0;
        if (mesh is ArrayMesh made) for (int i = 0; i < made.GetSurfaceCount(); i++) points += made.SurfaceGetArrayLen(i);
        return points;
    }

    protected override void Make() => IsStale = false;

    protected override void Renew()
    {
        var now = filter.sharedMesh;
        if ((ReferenceEquals(now, shown) && changes == now.Changes) || !Lives) return;
        shown = now;
        changes = now.Changes;
        Node.Mesh = last = ReferenceEquals(now, own) ? first : Whole(now);
    }

    // (A new one each time: a node keeps the looks it has only when it is given a whole mesh at once.)
    ArrayMesh Whole(Mesh from)
    {
        var made = new ArrayMesh { ResourceName = first.ResourceName };
        for (int sub = 0; sub < from.subMeshCount; sub++)
        {
            MeshMaker.Fill(made, from, sub, false);
            made.SurfaceSetMaterial(sub, first.SurfaceGetMaterial(sub));
        }

        return made;
    }

    internal override void OnGone()
    {
        if (isGone) return;
        if (Node is not null && GodotObject.IsInstanceValid(Node) && !ReferenceEquals(last, first) && ReferenceEquals(Node.Mesh, last)) Node.Mesh = first;
        base.OnGone();
    }
}
