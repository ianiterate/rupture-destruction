// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Picks the few corners that a piece's collision hull is made of.</summary>
    static class HullCorners
    {
        static readonly Vector3[] Ways = MakeWays();

        /// <summary>Adds at most 16 corners that span a cloud of points: the farthest point each of 16 ways.</summary>
        /// <param name="into">The list they are added to.</param>
        /// <param name="points">The cloud.</param>
        internal static void AddTo(List<Vector3> into, Vector3[] points)
        {
            int start = into.Count;
            foreach (var way in Ways)
            {
                float best = float.MinValue; Vector3 at = default;
                foreach (var p in points) { float d = Vector3.Dot(p, way); if (d > best) { best = d; at = p; } }
                bool have = false;
                for (int i = start; i < into.Count && !have; i++) have = (into[i] - at).sqrMagnitude < 1e-8f;
                if (!have) into.Add(at);
            }
        }

        // Along each axis, to each corner of a cube, and two more.
        static Vector3[] MakeWays()
        {
            var ways = new List<Vector3> { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2) ways.Add(new Vector3(x, y, z).normalized);
            ways.Add(new Vector3(1, 1, 0).normalized); ways.Add(new Vector3(-1, -1, 0).normalized);
            return ways.ToArray();
        }
    }
}
