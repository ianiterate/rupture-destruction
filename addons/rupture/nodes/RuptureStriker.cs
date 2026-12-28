using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Put it under a RigidBody3D (a wrecking ball, a shell, a car) and that body breaks what it runs into: the heavier and the
/// faster, the more. It loses the speed it gives away.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureStriker : Node, IPlayed
{
    /// <inheritdoc />
    string IPlayed.Doing => live ? live.Status : null;

    /// <inheritdoc />
    IReadOnlyList<PlayButton> IPlayed.Buttons => [];

    RuptureProjectile live;

    /// <summary>It is driven into buildings: it also clears the space its hull is about to fill.</summary>
    [Export] public bool Vehicle { get; set; }

    /// <summary>Vehicles: what is lower than this over the bottom of the hull is driven over, m.</summary>
    [Export] public float DrivesOver { get; set; } = 0.25f;

    /// <summary>Vehicles: the space cleared over the hull, m.</summary>
    [Export] public float Headroom { get; set; } = 0.4f;

    /// <summary>It leaves a bullet mark on what it strikes and does not break. (Only one no wider than a bullet: see RuptureBulletMarks.)</summary>
    [Export] public bool LeavesMarks { get; set; } = true;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Godot.Engine.IsEditorHint() || GetParent() is not RigidBody3D body) return;
        RuptureLoop.Need(body);
        // (Once the body and its shapes are all there.)
        Callable.From(() => Take(body)).CallDeferred();
    }

    void Take(RigidBody3D body)
    {
        // (By now it may have left again, with the body it was on.)
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        live = Adopted.Of(body).AddComponent<RuptureProjectile>();
        live.vehicle = Vehicle; live.drivesOver = DrivesOver; live.headroom = Headroom; live.leavesMarks = LeavesMarks;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        if (live) UnityEngine.Object.Destroy(live);
        live = null;
        RequestReady();     // (put in the scene again, it begins anew)
    }

    /// <inheritdoc />
    public override string[] _GetConfigurationWarnings() => RuptureChecker.About(this);
}
