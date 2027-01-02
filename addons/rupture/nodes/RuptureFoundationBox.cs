using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A box that marks what is held up for good. The pieces of a <see cref="RuptureObject"/> whose middle lies inside it stay where they are while
/// the rest can fall: a sign fixed at its top, a beam built into a wall. Without one, an object stands on its base. The box holds every object of the scene that
/// it reaches into, wherever it is in the tree, and one with even one piece in it no longer stands on its base. The parts of a
/// <see cref="RuptureBuilding"/> whose middle lies inside it are foundations too: bake that again after moving the box.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureFoundationBox : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureFoundationBox"/> class.</summary>
    public RuptureFoundationBox() : base(new RuptureFoundation()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureFoundation>();

    /// <summary>All there are in the scene that a node is in.</summary>
    /// <param name="one">The node. The scene need not be in play.</param>
    /// <returns>Those that are on, each with where that node is, seen from it.</returns>
    internal static List<(RuptureFoundationBox Box, Transform3D Place)> Round(Node3D one)
    {
        Node top = one;
        while (top.GetParent() is { } up and not Viewport) top = up;
        var all = new List<(RuptureFoundationBox, Transform3D)>();
        Find(top);
        return all;

        void Find(Node under)
        {
            if (under is RuptureFoundationBox { Enabled: true } box) all.Add((box, Seen(box, top).AffineInverse() * Seen(one, top)));
            foreach (var child in under.GetChildren()) Find(child);
        }
    }

    // (The top itself is where it is for both.)
    static Transform3D Seen(Node3D one, Node top) => one == top ? Transform3D.Identity : ObjectBody.Seen(one, top);

    /// <summary>Whether a point lies inside it.</summary>
    /// <param name="point">In its own space.</param>
    internal bool Contains(Godot.Vector3 point)
    {
        var from = (point - Middle).Abs();
        var half = Extent * 0.5f;
        return from.X <= half.X && from.Y <= half.Y && from.Z <= half.Z;
    }

    /// <summary>Whether a mesh reaches into it.</summary>
    /// <param name="mesh">It.</param>
    /// <param name="deep">Whether to its inside, where the middles of its pieces are, and not only its face.</param>
    internal bool Reaches(MeshInstance3D mesh, bool deep = false)
    {
        var round = new Aabb(Middle - Extent * 0.5f, Extent);
        foreach (var (own, place) in Round(mesh)) if (own == this) return round.Intersects(place * (deep ? Inside(mesh.Mesh.GetAabb(), place.Basis.Scale.Abs()) : mesh.Mesh.GetAabb()));
        return false;
    }

    static Aabb Inside(Aabb all, Godot.Vector3 scale)
    {
        const float Left = 0.2f;
        int thin = (int)(all.Size * scale).MinAxisIndex();
        var size = all.Size;
        size[thin] *= Left;
        return new Aabb(all.GetCenter() - size * 0.5f, size);
    }

    private protected override void Adapt(MonoBehaviour to) => ((RuptureFoundation)to).centre = Turned(((RuptureFoundation)Asked).centre);

    Godot.Vector3 Middle => ((RuptureFoundation)Asked).centre.G;

    /// <summary>How large it is, m.</summary>
    internal Godot.Vector3 Extent => ((RuptureFoundation)Asked).size.G.Abs();

    private protected override void Draw(ToolOutline lines)
    {
        lines.per = Godot.Vector3.One;      // (it grows with its node)
        lines.warm = true;
        lines.Box(Extent, Middle);
    }
}
