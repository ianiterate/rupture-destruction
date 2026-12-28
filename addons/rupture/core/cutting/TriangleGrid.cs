// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Triangles sorted into a grid of cells, to find the one nearest to a point without looking at them all.
    /// Nothing in it changes once it is made, so any number of threads may ask it at once.
    /// </summary>
    sealed class TriangleGrid
    {
        /// <summary>Which way a triangle must face to count.</summary>
        public enum Facing
        {
            /// <summary>Any way.</summary>
            Any,
            /// <summary>The way asked for.</summary>
            Same,
            /// <summary>The other way.</summary>
            Opposite,
        }

        const float Alike = 0.94f;   // two faces look the same way within 20 degrees

        readonly Vector3[] corners;
        readonly Vector3[] normals;
        readonly int[] groups;
        readonly Vector3 low;
        readonly float cell;
        readonly Vector3Int count;
        readonly int[] start, items;

        /// <summary>Initializes a new instance of the <see cref="TriangleGrid"/> class.</summary>
        /// <param name="corners">Three corners for each triangle.</param>
        /// <param name="groups">A number for each triangle, to ask for those of one group only. Null: all in group 0.</param>
        public TriangleGrid(Vector3[] corners, int[] groups = null)
        {
            this.corners = corners;
            this.groups = groups;
            int n = corners.Length / 3;
            normals = new Vector3[n];
            Vector3 lo = Vector3.zero, hi = Vector3.zero;
            for (int i = 0; i < corners.Length; i++)
            {
                if (i == 0) lo = hi = corners[0];
                lo = Vector3.Min(lo, corners[i]); hi = Vector3.Max(hi, corners[i]);
            }
            for (int i = 0; i < n; i++) normals[i] = Vector3.Cross(corners[3 * i + 1] - corners[3 * i], corners[3 * i + 2] - corners[3 * i]).normalized;
            low = lo;
            Vector3 size = hi - lo;
            float longest = Mathf.Max(size.x, size.y, size.z, 1e-5f);
            // About as many cells over the surface as there are triangles.
            cell = longest / Mathf.Clamp(Mathf.Sqrt(n) * 0.5f, 1f, 64f);
            count = new Vector3Int(Mathf.FloorToInt(size.x / cell) + 1, Mathf.FloorToInt(size.y / cell) + 1, Mathf.FloorToInt(size.z / cell) + 1);
            start = new int[count.x * count.y * count.z + 1];
            foreach (var (_, c) in Covered(n)) start[c + 1]++;
            for (int i = 1; i < start.Length; i++) start[i] += start[i - 1];
            items = new int[start[^1]];
            var filled = new int[start.Length];
            foreach (var (i, c) in Covered(n)) items[start[c] + filled[c]++] = i;
        }

        /// <summary>The way a triangle faces.</summary>
        public Vector3 NormalOf(int triangle) => normals[triangle];

        // Every cell each triangle's box reaches into.
        IEnumerable<(int triangle, int cell)> Covered(int n)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 a = corners[3 * i], b = corners[3 * i + 1], c = corners[3 * i + 2];
                Vector3Int from = CellOf(Vector3.Min(a, Vector3.Min(b, c))), to = CellOf(Vector3.Max(a, Vector3.Max(b, c)));
                for (int x = from.x; x <= to.x; x++)
                    for (int y = from.y; y <= to.y; y++)
                        for (int z = from.z; z <= to.z; z++) yield return (i, Number(x, y, z));
            }
        }

        int Number(int x, int y, int z) => (x * count.y + y) * count.z + z;

        Vector3Int CellOf(Vector3 p) => new(
            Mathf.Clamp(Mathf.FloorToInt((p.x - low.x) / cell), 0, count.x - 1),
            Mathf.Clamp(Mathf.FloorToInt((p.y - low.y) / cell), 0, count.y - 1),
            Mathf.Clamp(Mathf.FloorToInt((p.z - low.z) / cell), 0, count.z - 1));

        /// <summary>The triangle nearest to a point.</summary>
        /// <param name="p">The point.</param>
        /// <param name="within">No farther than this; also what is found nothing nearer than.</param>
        /// <param name="facing">Which way it must face, against <paramref name="normal"/>.</param>
        /// <param name="normal">The way asked for.</param>
        /// <param name="group">Only triangles of this group; below zero, any.</param>
        /// <returns>Its number, or -1 when there is none that near.</returns>
        public int Nearest(Vector3 p, float within, Facing facing = Facing.Any, Vector3 normal = default, int group = -1)
        {
            var asked = new Asked(p, facing, normal, group);
            var middle = CellOf(p);
            int best = -1, most = Mathf.Max(count.x, count.y, count.z);
            float bestD = within * within;
            for (int ring = 0; ring <= most; ring++)
            {
                // (Everything in the rings still to come is at least this far off.)
                float least = Mathf.Max(0, ring - 1) * cell;
                if (least * least > bestD) break;
                LookInRing(middle, ring, asked, ref best, ref bestD);
            }
            return best;
        }

        // What is looked for: the triangle nearest to a point, of those that face this way and are in this group.
        readonly struct Asked
        {
            public readonly Vector3 p, normal;
            public readonly Facing facing;
            public readonly int group;

            public Asked(Vector3 p, Facing facing, Vector3 normal, int group) => (this.p, this.facing, this.normal, this.group) = (p, facing, normal, group);
        }

        // The cells that lie so many from the middle one, along one axis or more. (bestD: how far the best is off, squared.)
        void LookInRing(Vector3Int middle, int ring, in Asked asked, ref int best, ref float bestD)
        {
            int x0 = Mathf.Max(0, middle.x - ring), x1 = Mathf.Min(count.x - 1, middle.x + ring);
            int y0 = Mathf.Max(0, middle.y - ring), y1 = Mathf.Min(count.y - 1, middle.y + ring);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    // On the ring's sides every cell of the row, between them only its two ends.
                    bool side = ring == 0 || Mathf.Abs(x - middle.x) == ring || Mathf.Abs(y - middle.y) == ring;
                    int step = side ? 1 : 2 * ring;
                    for (int z = middle.z - ring; z <= middle.z + ring; z += step)
                        if (z >= 0 && z < count.z) LookInCell(Number(x, y, z), asked, ref best, ref bestD);
                }
        }

        void LookInCell(int inCell, in Asked asked, ref int best, ref float bestD)
        {
            for (int k = start[inCell]; k < start[inCell + 1]; k++)
            {
                int i = items[k];
                if (!Counts(i, asked)) continue;
                float d = (Geometry.Closest(asked.p, corners[3 * i], corners[3 * i + 1], corners[3 * i + 2]) - asked.p).sqrMagnitude;
                // (Of two as near, the first: it must not depend on which cell was looked in first.)
                if (d > bestD || (Mathf.Approximately(d, bestD) && best >= 0 && i > best)) continue;
                bestD = d;
                best = i;
            }
        }

        bool Counts(int i, in Asked asked) =>
            (asked.group < 0 || groups == null || groups[i] == asked.group)
                && (asked.facing == Facing.Any || Vector3.Dot(normals[i], asked.normal) * (asked.facing == Facing.Same ? 1f : -1f) >= Alike);
    }
}
