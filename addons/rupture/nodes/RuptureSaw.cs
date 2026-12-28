using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A blade: whatever breakable thing it passes through is cut along its plane. An object that breaks is sliced in two, and its
/// parts can be sliced again; a building loses what is in the blade's slot. Put it where the blade is and move it, or put it under the
/// machine that carries it. By default the blade stands upright, in its own Y-Z plane.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureSaw : RuptureTool
{
    Godot.Vector3 size = new(0.05f, 1f, 1f);

    /// <summary>Initializes a new instance of the <see cref="RuptureSaw"/> class.</summary>
    public RuptureSaw() : base(new RuptureBlade()) { }

    /// <summary>How large the blade is, m: thin along the axis its plane is square to (Plane Axis).</summary>
    [Export]
    public Godot.Vector3 Size
    {
        get
        {
            return size;
        }

        set
        {
            size = value;
            if (Component && Component.TryGetComponent<BoxCollider>(out var box)) box.size = UnityEngine.Vector3.From(value);
            Changed();
        }
    }

    RuptureBlade Blade => Component as RuptureBlade;

    /// <summary>It cut something.</summary>
    /// <param name="cuts">How many cuts it has made by now.</param>
    [Signal] public delegate void CutMadeEventHandler(int cuts);

    /// <summary>How many cuts it has made.</summary>
    public int Cuts => Blade?.Cuts ?? 0;

    /// <summary>Cuts one thing along its plane, now, wherever the blade is.</summary>
    /// <param name="target">A RuptureObject or a RuptureBuilding.</param>
    /// <returns>Whether it was cut. Not if the blade misses it, or has just cut it.</returns>
    public bool Cut(Node target)
    {
        if (Blade is not { } blade || target is not RuptureNode { Cuttable: { } what }) return false;
        Carry();
        return blade.Cut(what);
    }

    private protected override MonoBehaviour AddTo(GameObject host)
    {
        var box = host.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = UnityEngine.Vector3.From(size);
        return host.AddComponent<RuptureBlade>();
    }

    private protected override void Prepare() => Blade.CutMade += (blade, _) => EmitSignal(SignalName.CutMade, blade.Cuts);

    // Its plane, and as a box what it feels.
    private protected override void Draw(ToolOutline lines)
    {
        lines.per = Godot.Vector3.One;      // (it grows with its node)
        lines.warm = true;
        lines.Box(size.Abs());
        int axis = (int)((RuptureBlade)Asked).planeAxis;
        var half = size.Abs() * 0.5f;
        Godot.Vector3 one = Godot.Vector3.Zero, other = Godot.Vector3.Zero;
        one[(axis + 1) % 3] = half[(axis + 1) % 3];
        other[(axis + 2) % 3] = half[(axis + 2) % 3];
        lines.Line(-one - other, one + other, true);
        lines.Line(one - other, other - one, true);
    }
}
