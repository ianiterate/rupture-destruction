using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

// How it is doing in play, and the less usual things that can be done to it.
public partial class RuptureObject
{
    /// <inheritdoc />
    private protected override string Doing => Live is not { } live || !live ? null : IsBroken ? $"Broken: {LoosePieces} loose pieces." : IsReady ? $"Whole. One blow of {BreakEnergy / 1000f:0.0} kJ breaks all of it." : "It is being cut.";

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [new("Restore", nameof(Restore), "Put it back whole.")];

    /// <summary>With Damage Adds Up: what it has taken so far, J.</summary>
    public float Damage => Live?.Damage ?? 0f;

    /// <summary>The same as a share of what breaks it: 0 untouched, 1 and it breaks.</summary>
    public float DamageShare => Live?.DamageShare ?? 0f;

    /// <summary>How hot it is, degrees C.</summary>
    public float Temperature => Live?.Temperature ?? HeatLimits.Cold;

    /// <summary>The share of its strength that heat has left it: 1 cold.</summary>
    public float StrengthLeft => Live?.StrengthLeft ?? 1f;

    /// <summary>How much of it there is, m3.</summary>
    public float Volume => Live?.Volume ?? 0f;

    /// <summary>As <see cref="Slice(Godot.Plane, float)"/>, but worked out beside the game over the next frames: for large meshes that must not cost a frame. <see cref="SlicedEventHandler">Sliced</see> tells when it is done.</summary>
    /// <param name="plane">The plane, in the world.</param>
    /// <param name="apart">How fast the two sides part, m/s.</param>
    /// <returns>Whether it is being worked out.</returns>
    public bool SliceSoon(Godot.Plane plane, float apart) => Live is { } live && live.SliceSoon(new UnityEngine.Plane(UnityEngine.Vector3.From(plane.Normal), -plane.D), apart);

    /// <summary>The object that a ray or a query met, whole or what still stands of it. (Its bodies are Rupture's own, so "collider" of what a query gives is empty.)</summary>
    /// <param name="body">The body it met: "rid" of what the query gives.</param>
    /// <returns>It, or null if the body is no such thing: a loose piece, a building, a body of the game's own.</returns>
    public static RuptureObject Of(Godot.Rid body) => Adopted.Find(body)?.frame.GetComponentInParent<BreakableObject>() is { } live && live ? live.gameObject.Node as RuptureObject : null;

    /// <summary>
    /// Slices what a ray met, beside the game over the next frames: a RuptureObject, or a part of one that was sliced before, which has no
    /// node of its own.
    /// </summary>
    /// <param name="body">The body it met: "rid" of what a ray query gives.</param>
    /// <param name="plane">The plane, in the world.</param>
    /// <param name="apart">How fast the two sides part, m/s.</param>
    /// <returns>Whether it is being worked out. Not if the body is no such thing.</returns>
    public static bool SliceMet(Godot.Rid body, Godot.Plane plane, float apart)
        => Adopted.Find(body)?.frame.GetComponentInParent<BreakableObject>() is { } live && live && live.SliceSoon(new UnityEngine.Plane(UnityEngine.Vector3.From(plane.Normal), -plane.D), apart);

    /// <summary>As <see cref="Cut"/>, but worked out beside the game over the next frames.</summary>
    /// <param name="shape">The shape: a convex mesh, such as a box, a cylinder or a wedge.</param>
    /// <param name="at">Where the shape is, in the world.</param>
    /// <param name="mode">What stays.</param>
    /// <returns>Whether it is being worked out.</returns>
    public bool CutSoon(Godot.Mesh shape, Godot.Transform3D at, ShapeCut mode) => Live is { } live && live.CutSoon(ShapeMesh.Read(shape, Godot.Transform3D.Identity), Matrix4x4.From(at), mode);
}
