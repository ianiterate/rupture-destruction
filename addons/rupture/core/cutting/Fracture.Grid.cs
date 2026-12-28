// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class Fracture
    {
        // Cells that ignore the axis: Voronoi distances measured across it only.
        static Vector3 Stretch3(Vector3 ax) => Vector3.one - Geometry.Abs(ax) * 0.98f;

        // Every part that a plane goes through becomes two.
        static List<MeshSlicer.Part> CutAll(List<MeshSlicer.Part> parts, Plane plane)
        {
            var next = new List<MeshSlicer.Part>();
            foreach (var p in parts)
                if (MeshSlicer.Slice(p, plane, out var a, out var c)) { next.Add(a); next.Add(c); }
                else next.Add(p);
            return next;
        }

        // Slices: each plane cuts right through every piece it meets.
        static List<MeshSlicer.Part> Sliced(MeshSlicer.Part part, List<Plane> planes, float minVolume)
        {
            var parts = new List<MeshSlicer.Part> { part };
            if (planes == null) return parts;
            foreach (var plane in planes) parts = CutAll(parts, plane);
            parts.RemoveAll(p => MeshSlicer.Volume(p) < minVolume);
            return parts;
        }

        // Slice: parallel cuts along the axis, evenly spaced with a little jitter.
        static List<MeshSlicer.Part> Layers(MeshSlicer.Part part, Bounds b, FractureSettings s, System.Random rng)
        {
            Vector3 ax = s.AxisVector;
            var planes = new List<Plane>();
            float lo = Vector3.Dot(b.min, ax), hi = Vector3.Dot(b.max, ax);
            for (int i = 1; i < s.pieces; i++)
            {
                float t = (i + ((float)rng.NextDouble() - 0.5f) * 0.4f) / s.pieces;
                planes.Add(new Plane(ax, ax * Mathf.Lerp(lo, hi, t)));
            }
            return Sliced(part, planes, s.minVolume);
        }

        // Voxels: even cuts along all three axes, cubes about amount of them over the part's bounds.
        static List<MeshSlicer.Part> Grid(MeshSlicer.Part part, Bounds b, FractureSettings s)
        {
            float cell = Mathf.Pow(Mathf.Max(1e-9f, b.size.x * b.size.y * b.size.z) / Mathf.Max(1, s.pieces), 1f / 3f);
            var planes = new List<Plane>();
            foreach (var n in new[] { Vector3.right, Vector3.up, Vector3.forward })
            {
                float lo = Vector3.Dot(b.min, n), hi = Vector3.Dot(b.max, n);
                int count = Mathf.Max(1, Mathf.RoundToInt((hi - lo) / cell));
                for (int i = 1; i < count; i++) planes.Add(new Plane(n, -Mathf.Lerp(lo, hi, i / (float)count)));
            }
            return Sliced(part, planes, s.minVolume);
        }
    }
}
