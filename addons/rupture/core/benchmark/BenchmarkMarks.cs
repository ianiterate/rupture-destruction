// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    // The bullet marks a building of the benchmark is given: spread evenly over its four sides, at the same places in every run.
    static class BenchmarkMarks
    {
        // Two shares that never repeat, so that a few marks are as evenly spread as many.
        const float Along = 0.618034f, Up = 0.7548777f;

        // Shoots at a building from all four sides. What goes through an opening leaves its mark on what is behind it, or none.
        public static void Leave(BakedBuilding building, int count)
        {
            if (count <= 0 || !building.structure) return;
            Physics.SyncTransforms();
            var box = building.structure.bounds;
            float away = box.extents.magnitude * 2f;
            for (int i = 0; i < count; i++)
            {
                var way = (i % 2 == 0 ? Vector3.forward : Vector3.right) * (i % 4 < 2 ? 1f : -1f);
                var side = Vector3.Cross(Vector3.up, way);
                float half = Mathf.Abs(Vector3.Dot(box.extents, side));
                var at = box.center + side * (half * (2f * Mathf.Repeat(i * Along, 1f) - 1f)) + Vector3.up * (box.extents.y * (2f * Mathf.Repeat(i * Up, 1f) - 1f));
                var ray = new Ray(building.transform.TransformPoint(at - way * away), building.transform.TransformDirection(way));
                if (RuptureWorld.Physics.Raycast(ray.origin, ray.direction, out var hit, away * 2f)) RuptureMarks.Leave(hit);
            }
        }
    }
}
