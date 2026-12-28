// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Points by where they lie, in cells of one size: to find those near a place or a line without going through all of them.</summary>
    sealed class PointGrid
    {
        // Per cell the last that was put in it; each says which was put there before it. -1: none.
        readonly Dictionary<Vector3Int, int> cells = new();
        readonly List<(int number, int before)> all = new();
        float cell = 1f;

        /// <summary>Begins anew, with nothing in it.</summary>
        /// <param name="wide">How wide a cell is, m.</param>
        internal void Begin(float wide)
        {
            cell = wide;
            cells.Clear();
            all.Clear();
        }

        Vector3Int CellOf(Vector3 p) => new(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));

        /// <summary>Puts a point in.</summary>
        /// <param name="p">Where it lies.</param>
        /// <param name="number">Its number.</param>
        internal void Add(Vector3 p, int number)
        {
            var key = CellOf(p);
            all.Add((number, cells.TryGetValue(key, out int before) ? before : -1));
            cells[key] = all.Count - 1;
        }

        /// <summary>The nearest point within a distance, or -1.</summary>
        /// <param name="p">Where to look.</param>
        /// <param name="within">How far, m.</param>
        /// <param name="points">All points by number.</param>
        internal int Nearest(Vector3 p, float within, List<Vector3> points)
        {
            int found = -1;
            float best = within * within;
            Vector3Int low = CellOf(p - Vector3.one * within), high = CellOf(p + Vector3.one * within);
            for (int x = low.x; x <= high.x; x++)
                for (int y = low.y; y <= high.y; y++)
                    for (int z = low.z; z <= high.z; z++)
                    {
                        if (!cells.TryGetValue(new Vector3Int(x, y, z), out int at)) continue;
                        for (; at >= 0; at = all[at].before)
                        {
                            int i = all[at].number;
                            float far = (points[i] - p).sqrMagnitude;
                            if (far > best) continue;
                            best = far;
                            found = i;
                        }
                    }

            return found;
        }

        /// <summary>The points on a line from one place to another, in their order along it.</summary>
        /// <param name="from">Where it starts.</param>
        /// <param name="to">Where it ends.</param>
        /// <param name="within">How far off it a point may lie, m.</param>
        /// <param name="points">All points by number.</param>
        /// <param name="found">How far along each lies, and its number.</param>
        internal void Along(Vector3 from, Vector3 to, float within, List<Vector3> points, List<(float far, int number)> found)
        {
            found.Clear();
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 1e-6f) return;
            way /= length;
            // Cell by cell along its longest axis; the box round each stretch of it.
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / cell));
            Vector3Int hadLow = default, hadHigh = default;
            for (int i = 0; i < steps; i++)
            {
                Vector3 a = from + way * (length * i / steps), b = from + way * (length * (i + 1) / steps);
                Vector3Int low = CellOf(Vector3.Min(a, b) - Vector3.one * within), high = CellOf(Vector3.Max(a, b) + Vector3.one * within);
                for (int x = low.x; x <= high.x; x++)
                    for (int y = low.y; y <= high.y; y++)
                        for (int z = low.z; z <= high.z; z++)
                        {
                            // (Seen in the stretch before.)
                            if (i > 0 && x >= hadLow.x && x <= hadHigh.x && y >= hadLow.y && y <= hadHigh.y && z >= hadLow.z && z <= hadHigh.z) continue;
                            if (cells.TryGetValue(new Vector3Int(x, y, z), out int last)) Take(last);
                        }

                hadLow = low; hadHigh = high;
            }

            found.Sort(ByFar);

            void Take(int at)
            {
                for (; at >= 0; at = all[at].before)
                {
                    int n = all[at].number;
                    float far = Vector3.Dot(points[n] - from, way);
                    if (far > 0f && far < length && (from + way * far - points[n]).sqrMagnitude <= within * within) found.Add((far, n));
                }
            }
        }

        static int ByFar((float far, int number) x, (float far, int number) y)
        {
            int nearer = x.far.CompareTo(y.far);
            return nearer != 0 ? nearer : x.number.CompareTo(y.number);
        }
    }
}
