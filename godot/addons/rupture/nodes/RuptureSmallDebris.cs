using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// The thousands of small bits that fly off when something breaks. They are only drawn: they fall, bounce and lie still, and nothing collides
/// with them. It is there without a node; put one in the scene to say how many there may be, where they land and how they go.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureSmallDebris : RuptureTool
{
    // (Here all of it is drawn in a few calls anyway.)
    static readonly Settings settings = Settings.Of(typeof(RuptureDebris), nameof(RuptureDebris.oneCall));

    /// <summary>Initializes a new instance of the <see cref="RuptureSmallDebris"/> class.</summary>
    public RuptureSmallDebris() : base(new RuptureDebris(), settings) { }

    /// <summary>How many bits there are now, flying or lying.</summary>
    public static int Active => RuptureDebris.Active;

    /// <inheritdoc />
    private protected override string Doing => $"{Active} bits, flying or lying.";

    /// <summary>Throws a handful of bits, for a blow of the game's own.</summary>
    /// <param name="point">Where from.</param>
    /// <param name="velocity">The velocity they scatter round, m/s.</param>
    /// <param name="count">How many.</param>
    /// <param name="look">What they look like: the material of what was struck.</param>
    public static void Throw(Godot.Vector3 point, Godot.Vector3 velocity, int count, Godot.Material look) => RuptureDebris.Burst(UnityEngine.Vector3.From(point), UnityEngine.Vector3.From(velocity), count, UnityEngine.Material.Of(look));

    // (One that Rupture made for itself, before this was there, makes way.)
    private protected override MonoBehaviour AddTo(GameObject host)
    {
        var usual = UnityEngine.Object.FindAnyObjectByType<RuptureDebris>();
        if (usual) UnityEngine.Object.Destroy(usual.gameObject);
        return host.AddComponent<RuptureDebris>();
    }
}
