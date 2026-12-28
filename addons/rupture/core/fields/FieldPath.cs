// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The line a <see cref="RuptureField"/> follows: its children, in their order.</summary>
    sealed class FieldPath
    {
        readonly List<Vector3> points = new();
        readonly List<float> before = new();    // m along the path up to each point

        /// <summary>Its points, world space.</summary>
        internal IReadOnlyList<Vector3> Points => points;

        /// <summary>How long it is, m.</summary>
        internal float Length => before.Count > 0 ? before[^1] : 0f;

        /// <summary>Reads it.</summary>
        /// <param name="parent">Its children are the points.</param>
        internal void Take(Transform parent)
        {
            points.Clear();
            before.Clear();
            for (int i = 0; i < parent.childCount; i++)
            {
                Vector3 at = parent.GetChild(i).position;
                before.Add(i == 0 ? 0f : before[i - 1] + (at - points[i - 1]).magnitude);
                points.Add(at);
            }
        }

        /// <summary>The place on it nearest to a point.</summary>
        /// <param name="p">The point, world space.</param>
        /// <param name="along">The way it goes there, of length 1. Zero for a path of one point.</param>
        /// <param name="way">How far along it that is, m.</param>
        /// <returns>World space.</returns>
        internal Vector3 Nearest(Vector3 p, out Vector3 along, out float way)
        {
            Vector3 best = points[0];
            float nearest = (p - best).sqrMagnitude;
            along = Vector3.zero;
            way = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 from = points[i - 1], stretch = points[i] - from;
                float length = before[i] - before[i - 1];
                if (length < 1e-4f) continue;
                float share = Mathf.Clamp01(Vector3.Dot(p - from, stretch) / (length * length));
                Vector3 at = from + stretch * share;
                float far = (p - at).sqrMagnitude;
                // (The first stretch counts also where its start is the nearest: the path goes somewhere there.)
                if (far >= nearest && along != Vector3.zero) continue;
                (nearest, best, along, way) = (far, at, stretch / length, before[i - 1] + length * share);
            }

            return best;
        }

        /// <summary>The box round it.</summary>
        internal Bounds Round()
        {
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) box.Encapsulate(point);
            return box;
        }
    }
}
