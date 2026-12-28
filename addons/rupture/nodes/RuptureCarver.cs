using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A cutter with a shape of its own: it carves a hole in every breakable thing it reaches, or parts it along the shape. Put it where
/// the cut should be and call <see cref="Cut()"/>, or tick Cut At Start. Its shape is a mesh that is put under it, or a cube of one
/// metre: any that is convex, such as a box, a cylinder or a wedge. It may be given another while the game runs.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureCarver : RuptureTool
{
    // The tools look along -Z, what they hold along +Z.
    static readonly Transform3D turned = new(new Basis(Godot.Vector3.Up, System.MathF.PI), Godot.Vector3.Zero);

    /// <summary>Initializes a new instance of the <see cref="RuptureCarver"/> class.</summary>
    public RuptureCarver() : base(new RuptureCutter()) { }

    (Godot.Mesh mesh, Transform3D place) read;

    RuptureCutter Cutter => Component as RuptureCutter;

    /// <summary>It cut what it reached.</summary>
    /// <param name="things">How many things.</param>
    [Signal] public delegate void CutMadeEventHandler(int things);

    /// <summary>How many things it has cut.</summary>
    public int Cuts => Cutter?.Cuts ?? 0;

    /// <summary>Cuts everything its shape reaches, now, wherever it is.</summary>
    /// <returns>How many things were cut.</returns>
    public int Cut()
    {
        if (!Cutter) return 0;
        Carry();
        Look();
        return Cutter.Cut();
    }

    /// <summary>Cuts one object with its shape, now, wherever it is.</summary>
    /// <param name="target">The object.</param>
    /// <returns>How many parts of it stay; 0 if it was not cut.</returns>
    public int Cut(RuptureObject target)
    {
        if (!Cutter || target?.Live is not { } live) return 0;
        Carry();
        Look();
        return Cutter.Cut(live).Count;
    }

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [new("Cut", nameof(Cut), "Cut everything its shape reaches, now.")];

    private protected override MonoBehaviour AddTo(GameObject host)
    {
        if (OwnMesh is { } own) host.AddComponent<TheirRenderer>().Take(own, UnityEngine.Material.Of(UsualLooks.Plain));
        var cutter = host.AddComponent<RuptureCutter>();
        cutter.shape = ShapeMesh.Read(Shape(out var place), turned * place);
        read = (Shape(out place), place);
        return cutter;
    }

    // Its shape may have been changed or moved since it last cut.
    void Look()
    {
        var now = (Shape(out var place), place);
        if (now == read) return;
        read = now;
        Cutter.shape = ShapeMesh.Read(now.Item1, turned * place);
    }

    private protected override void Prepare() => Cutter.CutMade += (_, things) => EmitSignal(SignalName.CutMade, things);

    private protected override void Draw(ToolOutline lines)
    {
        lines.per = Godot.Vector3.One;      // (it grows with its node)
        lines.warm = true;
        ShapeMesh.Edges(Shape(out var place), place, lines);
    }

    MeshInstance3D OwnMesh
    {
        get
        {
            foreach (var child in GetChildren()) if (child is MeshInstance3D { Mesh: not null } mesh) return mesh;
            return null;
        }
    }

    /// <summary>What it cuts with, and where that is on this node.</summary>
    internal Godot.Mesh Shape(out Transform3D place)
    {
        var own = OwnMesh;
        place = own?.Transform ?? Transform3D.Identity;
        return own?.Mesh ?? ShapeMesh.Cube;
    }
}
