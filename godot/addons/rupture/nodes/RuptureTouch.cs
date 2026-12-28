using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A ball that sets off whatever breakable thing it reaches: move it through a scene, by hand, with an animation or along a path.
/// For destruction with no striker: a crack that runs up a wall, the path of a monster, a demolition on time.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureTouch : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureTouch"/> class.</summary>
    public RuptureTouch() : base(new RuptureActivator()) { }

    RuptureActivator Ball => Component as RuptureActivator;

    /// <summary>The mass it has freed so far, kg.</summary>
    public float Freed => Ball?.Freed ?? 0f;

    /// <summary>Sets off what it reaches, now. It does so by itself, again and again, while it is on.</summary>
    /// <returns>The mass freed, kg.</returns>
    public float Work()
    {
        if (Ball is not { } ball) return 0f;
        Carry();
        return ball.Work();
    }

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [new("Work Now", nameof(Work), "Break what its ball reaches, now.")];

    private protected override void Adapt(MonoBehaviour to) => ((RuptureActivator)to).push = Turned(((RuptureActivator)Asked).push);

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureActivator>();

    private protected override void Draw(ToolOutline lines) => lines.Sphere(Godot.Vector3.Zero, ((RuptureActivator)Asked).radius);
}
