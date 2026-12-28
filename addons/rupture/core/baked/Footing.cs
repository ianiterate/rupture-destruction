// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>What a storey of a baked building stands on, and whether what is above it stands over that.</summary>
    sealed class Footing
    {
        const float OnTheEdge = 0.05f;      // m: so near to a foot of two points or one still stands on it

        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingLevels levels;
        readonly PieceStrength strength;
        readonly PartStrains strains;

        /// <summary>Where the building still holds together across the level last looked at, in its plan.</summary>
        internal readonly List<Vector2> supports = new();
        readonly List<Vector2> hull = new();
        readonly HashSet<int> unburdened = new();

        /// <summary>Initializes a new instance of the <see cref="Footing"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal Footing(BakedBuilding building)
        {
            pieces = building.pieces;
            links = building.links;
            levels = building.levels;
            strength = building.strength;
            strains = building.strains;
        }

        /// <summary>Where the building still holds together across a level, into `supports`. Returns how much that can carry, kg.</summary>
        internal float FindSupports(int level)
        {
            supports.Clear();
            float capacity = 0f;
            int idle = 0;       // of glass that carries nothing: they come first in the list
            foreach (int i in levels.across[level])
            {
                if (!links.Joins(i)) continue;
                capacity += links.crush[i] * Mathf.Min(strength.Of(links.a[i]), strength.Of(links.b[i]));
                supports.Add(new Vector2(links.point[i].x, links.point[i].z));
                if (links.crush[i] <= 0f) { (supports[idle], supports[^1]) = (supports[^1], supports[idle]); idle++; }
            }

            // (With nothing but glass left it still stands on that, and is far too heavy for it.)
            if (idle < supports.Count) supports.RemoveRange(0, idle);
            return capacity;
        }

        /// <summary>The middle of what still holds a level up.</summary>
        internal Vector2 Held()
        {
            Vector2 held = Vector2.zero;
            foreach (var p in supports) held += p;
            return held / supports.Count;
        }

        /// <summary>Whether a point lies over the outline of the supports, at least a margin inside it.</summary>
        internal bool Over(Vector2 p, float margin)
        {
            Hull(supports, hull);
            if (hull.Count == 1) return (hull[0] - p).magnitude <= OnTheEdge;
            if (hull.Count == 2)
            {
                Vector2 d = hull[1] - hull[0];
                float t = Mathf.Clamp01(Vector2.Dot(p - hull[0], d) / Mathf.Max(d.sqrMagnitude, 1e-9f));
                return (hull[0] + d * t - p).magnitude <= OnTheEdge;
            }
            // Counter-clockwise outline: inside is to the left of every edge. A small outline keeps a smaller margin.
            float least = float.MaxValue;
            for (int i = 0; i < hull.Count; i++)
            {
                Vector2 a = hull[i], b = hull[(i + 1) % hull.Count], e = (b - a).normalized;
                least = Mathf.Min(least, e.x * (p.y - a.y) - e.y * (p.x - a.x));
            }
            return least >= margin || (least >= 0f && Narrow(margin));
        }

        bool Narrow(float margin)
        {
            // An outline too small to have a point a margin inside it: being inside at all is enough.
            Vector2 lo = hull[0], hi = hull[0];
            foreach (var h in hull) { lo = Vector2.Min(lo, h); hi = Vector2.Max(hi, h); }
            return Mathf.Min(hi.x - lo.x, hi.y - lo.y) < margin * 4f;
        }

        // Convex outline of points, counter-clockwise (Andrew's monotone chain).
        static void Hull(List<Vector2> points, List<Vector2> into)
        {
            into.Clear();
            points.Sort((a, b) =>
            {
                int byX = a.x.CompareTo(b.x);
                return byX != 0 ? byX : a.y.CompareTo(b.y);
            });
            static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            for (int pass = 0; pass < 2; pass++)
            {
                int start = into.Count;
                for (int j = 0; j < points.Count; j++)
                {
                    var p = pass == 0 ? points[j] : points[points.Count - 1 - j];
                    while (into.Count >= start + 2 && Cross(into[^2], into[^1], p) <= 0f) into.RemoveAt(into.Count - 1);
                    into.Add(p);
                }
                into.RemoveAt(into.Count - 1);
            }
            if (into.Count == 0 && points.Count > 0) into.Add(points[0]);
        }

        /// <summary>Where the building still holds together across a level without the elements that carry too much, into `supports`.</summary>
        internal void FindUnburdened(int level)
        {
            unburdened.Clear();
            foreach (var (source, _, _) in strains.overloaded) unburdened.Add(pieces.ElementOf(source));
            supports.Clear();
            foreach (int i in levels.across[level])
                if (links.Joins(i) && !unburdened.Contains(pieces.elementOf[links.a[i]]) && !unburdened.Contains(pieces.elementOf[links.b[i]]))
                    supports.Add(new Vector2(links.point[i].x, links.point[i].z));
        }
    }
}
