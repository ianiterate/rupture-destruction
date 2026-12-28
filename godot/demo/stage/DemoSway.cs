using System;
using Godot;

namespace Rupture.Demo;

/// <summary>Sways a chain of bones from side to side, each bending against the one it hangs from: a stand-in for an animation, so the Animated scene needs none.</summary>
public partial class DemoSway : Skeleton3D
{
    double time;

    /// <summary>How far each bone bends against the one below it, degrees.</summary>
    [Export] public float Degrees { get; set; } = 9f;

    /// <summary>The time of one sway there and back, s.</summary>
    [Export] public float Period { get; set; } = 2.6f;

    /// <summary>Where in its sway it starts, 0 to 1.</summary>
    [Export] public float Offset { get; set; }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        float bend = MathF.Sin(((float)time / Period + Offset) * MathF.Tau) * Mathf.DegToRad(Degrees);
        // (The foot stays put.)
        for (int bone = 1; bone < GetBoneCount(); bone++) SetBonePoseRotation(bone, new Quaternion(Vector3.Back, bend));
    }
}
