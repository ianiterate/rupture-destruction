using UnityEngine;

namespace Rupture;

/// <content>How high the ground is under a bit of debris, asked of Godot in its own way.</content>
public partial class RuptureDebris
{
    const float Deepest = 60f;      // m: past that it is as good as gone

    float GroundUnder(Vector3 p)
    {
        float lowest = p.y - Deepest, height = GroundRay.Under(p + Vector3.up * 0.5f, 300f, (uint)ground.value);
        return float.IsNaN(height) ? lowest : Mathf.Max(height, lowest);
    }
}
