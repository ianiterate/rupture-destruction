using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// A charge: put it where the blast should be and call Explode, or tick Explode At Start.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureCharge : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureCharge"/> class.</summary>
    public RuptureCharge() : base(new RuptureBomb()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureBomb>();

    // How far it breaks, and how far it throws what is loose.
    private protected override void Draw(ToolOutline lines)
    {
        float radius = ((RuptureBomb)Asked).Radius;
        lines.warm = true;
        lines.Sphere(Godot.Vector3.Zero, radius);
        lines.Sphere(Godot.Vector3.Zero, radius * 1.5f, true);
    }

    /// <summary>How far the blast reaches with this energy, or the radius that was set, m.</summary>
    public float Radius => (Component as RuptureBomb ?? (RuptureBomb)Asked).Radius;

    /// <summary>Whether its fuse burns.</summary>
    public bool Burning => Component is RuptureBomb { Burning: true };

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [new("Explode", nameof(Explode), "Set it off now.")];

    /// <summary>It went off.</summary>
    /// <param name="freed">The mass it broke loose, kg.</param>
    [Signal] public delegate void ExplodedEventHandler(float freed);

    private protected override void Prepare() => ((RuptureBomb)Component).Exploded += (_, freed) => EmitSignal(SignalName.Exploded, freed);

    /// <summary>Sets it off where it is now: the blast comes after its delay.</summary>
    public void Explode()
    {
        if (Component is not RuptureBomb bomb) return;
        Carry();
        bomb.Explode();
    }
}
