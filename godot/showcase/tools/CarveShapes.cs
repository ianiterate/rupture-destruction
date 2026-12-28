using System.Collections.Generic;
using Godot;

namespace Rupture.Showcase;

/// <summary>What the carving tool cuts out: convex shapes that go in along Y.</summary>
static class CarveShapes
{
    const float Deep = 1.6f;    // m

    /// <summary>Makes them all: round, with six and with four sides, and a slot.</summary>
    internal static IEnumerable<Mesh> All()
    {
        yield return Sided(32, 0.34f);
        yield return Sided(6, 0.42f);
        yield return Sided(4, 0.45f);
        yield return new Godot.BoxMesh { Size = new Vector3(1.3f, Deep, 0.16f) };
    }

    static CylinderMesh Sided(int sides, float wide) => new() { TopRadius = wide, BottomRadius = wide, Height = Deep, RadialSegments = sides, Rings = 0 };
}
