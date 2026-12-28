using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Something that heat makes soft: it sags where it is hot, bends under what lies on it, and in the end melts, from the side the heat
/// comes from. What has melted runs down, pools on the floor and sets there. Put its MeshInstance3D under it, closed and with
/// thickness, and hold a <see cref="RuptureFlame"/> to it. Put under a <see cref="RuptureObject"/> instead, it makes that meltable: it
/// also breaks more easily while it is hot, and in the shape it was bent to.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureMeltable : RuptureMeshNode
{
    static readonly Settings settings = Settings.Of(typeof(MeltableObject)).Under(new (string, string[])[]
    {
        ("Softness", new[] { nameof(MeltableObject.heldBy), nameof(MeltableObject.flow), nameof(MeltableObject.load), nameof(MeltableObject.coolTime) }),
        ("Glow", new[] { nameof(MeltableObject.glow), nameof(MeltableObject.glowLight) }),
        ("Fineness", new[] { nameof(MeltableObject.detail), nameof(MeltableObject.drops) }),
    });

    /// <summary>Initializes a new instance of the <see cref="RuptureMeltable"/> class.</summary>
    public RuptureMeltable() : base(new MeltableObject(), settings) { }

    /// <summary>It gives way to its weight for the first time.</summary>
    [Signal] public delegate void SoftenedEventHandler();

    /// <summary>The object in play, with everything Rupture can do to it; null in the editor and when it has no mesh.</summary>
    public MeltableObject Live => Here as MeltableObject;

    /// <summary>Its hottest point, degrees C.</summary>
    public float Hottest => Live ? Live.Hottest : HeatLimits.Cold;

    /// <summary>The share of its strength it has left, over all of it: 1 cold.</summary>
    public float Strength => Live ? Live.Strength : 1f;

    /// <summary>The share of it that has melted and run off: 0 none, 1 all.</summary>
    public float Melted => Live ? Live.Melted : 0f;

    /// <summary>Whether heat has changed its shape.</summary>
    public bool IsBent => Live is { IsBent: true };

    /// <summary>How hot it is near a point, degrees C.</summary>
    /// <param name="point">The point, in the world.</param>
    /// <returns>That of its nearest part, or of the nearest of what has melted.</returns>
    public float TemperatureAt(Godot.Vector3 point) => Live ? Live.TemperatureAt(UnityEngine.Vector3.From(point)) : HeatLimits.Cold;

    /// <summary>Holds a heat to it for a moment: a spell, a fuse, a welding torch of your own.</summary>
    /// <param name="point">The middle of the heat, in the world.</param>
    /// <param name="radius">How far it reaches, m.</param>
    /// <param name="temperature">How hot its middle is, degrees C.</param>
    /// <param name="seconds">For how long: the length of a physics step when it is called in each.</param>
    public void Heat(Godot.Vector3 point, float radius, float temperature, float seconds) { if (Live) Live.Heated(UnityEngine.Vector3.From(point), radius, temperature, seconds); }

    /// <summary>Puts it back as it was: straight, cold and stiff.</summary>
    public void Restore() { if (Live) Live.Restore(); }

    /// <summary>Puts everything that melted or bent in the scene back as it was.</summary>
    /// <returns>How many had been hot.</returns>
    public static int RestoreAll() => MeltableObject.RestoreAll();

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [new("Restore", nameof(Restore), "Put it back as it was: straight, cold and stiff.")];

    private protected override string WithoutMesh => "It has no mesh, so there is nothing to melt. Put a MeshInstance3D under it, or put it under a RuptureObject.";

    bool HasOwner => GetParent() is RuptureObject;

    /// <summary>What of these is right under a node; null if none is.</summary>
    internal static RuptureMeltable Under(Node one)
    {
        foreach (var child in one.GetChildren()) if (child is RuptureMeltable found) return found;
        return null;
    }

    /// <summary>Makes an object meltable that is being made.</summary>
    internal void Join(GameObject made)
    {
        var live = made.AddComponent<MeltableObject>();
        Component = live;
        HandOver(live);
        if (Matter != null) live.material = Matter.Named();
        live.Softened += _ => EmitSignal(SignalName.Softened);
    }

    /// <summary>What it melts: the meshes under it, or those of the object it is under. Null: there are none.</summary>
    internal ObjectBody Melts() => ObjectBody.Of(HasOwner ? GetParent<RuptureObject>() : this);

    /// <summary>A stand-in of it that is never in play, for a look at what heat does to it. The caller takes it away again.</summary>
    /// <param name="body">Its meshes: see <see cref="Melts"/>.</param>
    internal MeltableObject Sample(ObjectBody body)
    {
        var sample = body.Stand(false).AddComponent<MeltableObject>();
        sample.enabled = false;
        HandOver(sample);
        var matter = Matter ?? (GetParent() is RuptureObject owner ? owner.Matter ?? RuptureMatter.Concrete : null);
        if (matter != null) sample.material = matter.Named();
        return sample;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        // (Under an object it is that which makes it: see Join.)
        if (Godot.Engine.IsEditorHint() || HasOwner || !Enter()) return;
        Loop.Hold();
        var made = Body.Enter(Moves);
        Join(made);
        Loop.Release();
        Body.Weigh(Body.Volume * Live.Matter.density);
        Physics.SyncTransforms();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        // (Taken off an object, it leaves that in the shape it has.)
        if (Body == null && Component) UnityEngine.Object.Destroy(Component);
        base._ExitTree();
    }
}
