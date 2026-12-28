using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Put it under a body of metal that blows dent and nothing breaks: a car, a container, a lamp post, a tank. Every mesh under that
/// body dents where something strikes it, where it strikes something and where a blast is near, and stays so until
/// <see cref="Restore"/>. A long thin part also bends. Only the look changes: it collides as before. A <see cref="RuptureObject"/> of steel and
/// the steel in a building dent by themselves and do not need it.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureDentable : RuptureNode
{
    /// <summary>Initializes a new instance of the <see cref="RuptureDentable"/> class.</summary>
    public RuptureDentable() : base(new DentableObject(), Settings.Of(typeof(DentableObject))) { }

    /// <summary>A blow has dented it.</summary>
    /// <param name="at">Where, in the world.</param>
    [Signal] public delegate void DentedEventHandler(Godot.Vector3 at);

    /// <summary>What it is made of: the stronger it is (Tensile), the less it dents. Empty: steel.</summary>
    [Export] public RuptureMatter Matter { get; set; }

    /// <summary>The object in play, with everything Rupture can do to it; null in the editor.</summary>
    public DentableObject Live => Component as DentableObject;

    /// <summary>How many dents are in it.</summary>
    public int Dents => Live ? Live.Dents : 0;

    /// <summary>Dents it, for a blow of your game's own. Collisions and blasts do so by themselves.</summary>
    /// <param name="point">Where it is struck, in the world.</param>
    /// <param name="way">The way the blow goes, of any length.</param>
    /// <param name="energy">What the blow brings, J: a hammer about 100, a car at walking pace a few thousand.</param>
    /// <returns>Whether it left a dent.</returns>
    public bool Dent(Godot.Vector3 point, Godot.Vector3 way, float energy) => Live && Live.Dent(UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(way), energy);

    /// <summary>Dents it, for a blow of something of a given size.</summary>
    /// <param name="point">Where it is struck, in the world.</param>
    /// <param name="way">The way the blow goes, of any length.</param>
    /// <param name="energy">What the blow brings, J.</param>
    /// <param name="radius">How large what strikes it is, m.</param>
    /// <returns>Whether it left a dent.</returns>
    public bool Dent(Godot.Vector3 point, Godot.Vector3 way, float energy, float radius) => Live && Live.Dent(UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(way), energy, radius);

    /// <summary>Takes every dent out of it.</summary>
    public void Restore() { if (Live) Live.Restore(); }

    /// <summary>Takes the dents out of everything in the scene that has a RuptureDentable.</summary>
    /// <returns>How many had any.</returns>
    public static int RestoreAll() => DentableObject.RestoreAll();

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint() || GetParent() is not PhysicsBody3D body) return;
        RuptureLoop.Need(body);
        // (Once the body, its shapes and its meshes are all there.)
        Callable.From(() => Take(body)).CallDeferred();
    }

    void Take(PhysicsBody3D body)
    {
        // (By now it may have left again, with all it was in.)
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        var held = Adopted.Of(body);
        TheirMeshes.Of(held, body);
        Loop.Hold();
        var live = held.AddComponent<DentableObject>();
        Component = live;
        HandOver();
        if (Matter != null) live.material = Matter.Named();
        live.Dented += (_, at) => EmitSignal(SignalName.Dented, at.G);
        Loop.Release();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (Live) { Live.Restore(); UnityEngine.Object.Destroy(Live); }
        Component = null;
        RequestReady();     // (put in the scene again, it begins anew)
    }
}
