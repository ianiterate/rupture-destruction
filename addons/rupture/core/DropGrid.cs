// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How a mesh is shared out over the drops it melts into: an even grid laid through it at its real size, and for each
    /// place in the grid how much of it is full. So the drops weigh as much as the mesh does, thin parts and all.
    /// </summary>
    sealed class DropGrid
    {
        const int Rays = 3;                  // to a side of a place in the grid
        const int Widest = 160;              // places along one side

        /// <summary>How far apart the drops lie, m.</summary>
        internal float Spacing { get; private set; }
        /// <summary>The corner the grid begins at. Its outermost places are empty.</summary>
        internal Vector3 Low { get; private set; }
        internal Vector3Int Size { get; private set; }
        /// <summary>For each place, the share of it that is full: 0 to 1.</summary>
        internal float[] Full { get; private set; }

        /// <summary>Initializes a new instance of the <see cref="DropGrid"/> class: the grid of a closed mesh.</summary>
        /// <param name="vertices">Its points, at its real size.</param>
        /// <param name="triangles">Its triangles.</param>
        /// <param name="volume">What it holds, m3.</param>
        /// <param name="drops">About how many drops it is to make.</param>
        internal DropGrid(Vector3[] vertices, int[] triangles, float volume, int drops)
        {
            var box = new Bounds(vertices[0], Vector3.zero);
            foreach (var v in vertices) box.Encapsulate(v);
            float longest = Mathf.Max(box.size.x, box.size.y, box.size.z, 0.01f);
            Spacing = Mathf.Max(Mathf.Pow(Mathf.Max(volume, 1e-9f) / Mathf.Max(1, drops), 1f / 3f), longest / (Widest - 4));
            Vector3Int n = Vector3Int.zero;
            for (int k = 0; k < 3; k++) n[k] = Mathf.Max(1, Mathf.CeilToInt(box.size[k] / Spacing - 1e-3f)) + 2;
            Size = n;
            Low = box.center - (Vector3)n * (Spacing * 0.5f);
            Full = new float[n.x * n.y * n.z];
            Fill(vertices, triangles);
            // (The lines go through it here and there only: what they miss of its volume is shared out over all.)
            float sum = 0f;
            foreach (float full in Full) sum += full;
            float by = Mathf.Clamp(volume / Mathf.Max(1e-9f, sum * Spacing * Spacing * Spacing), 0.8f, 1.25f);
            for (int i = 0; i < Full.Length; i++) Full[i] *= by;
        }

        internal int IndexOf(int x, int y, int z) => x + Size.x * (y + Size.y * z);

        internal Vector3 MiddleOf(int x, int y, int z) => Low + new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * Spacing;

        /// <summary>How full it is round a place: over the three by three by three drops nearest to it, smoothly. (For jobs too.)</summary>
        internal static float FullAt(NativeArray<float> full, Vector3Int size, Vector3 low, float spacing, Vector3 p, out Vector3 slope)
        {
            slope = Vector3.zero;
            Vector3 u = (p - low) / spacing - Vector3.one * 0.5f;
            int x = Mathf.RoundToInt(u.x), y = Mathf.RoundToInt(u.y), z = Mathf.RoundToInt(u.z);
            float dx = u.x - x, dy = u.y - y, dz = u.z - z, sum = 0f;
            for (int k = 0; k < 27; k++)
            {
                int ox = k % 3 - 1, oy = k / 3 % 3 - 1, oz = k / 9 - 1, ax = x + ox, ay = y + oy, az = z + oz;
                if (ax < 0 || ay < 0 || az < 0 || ax >= size.x || ay >= size.y || az >= size.z) continue;
                float there = full[ax + size.x * (ay + size.y * az)];
                if (there == 0f) continue;
                float wx = Part(ox, dx), wy = Part(oy, dy), wz = Part(oz, dz);
                sum += there * wx * wy * wz;
                slope += new Vector3(Steep(ox, dx) * wy * wz, wx * Steep(oy, dy) * wz, wx * wy * Steep(oz, dz)) * there;
            }
            return sum;
        }

        static float Part(int side, float d) => side == 0 ? 0.75f - d * d : side < 0 ? 0.5f * (0.5f - d) * (0.5f - d) : 0.5f * (0.5f + d) * (0.5f + d);
        static float Steep(int side, float d) => side == 0 ? -2f * d : side < 0 ? d - 0.5f : 0.5f + d;

        // Lines straight up through the mesh: between every other two crossings they are inside it.
        void Fill(Vector3[] vertices, int[] triangles)
        {
            int nx = Size.x * Rays;
            var crossings = new List<float>[nx * Size.z * Rays];
            for (int t = 0; t < triangles.Length; t += 3) Cross(vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]], crossings);
            for (int i = 0; i < crossings.Length; i++)
            {
                var line = crossings[i];
                if (line == null) continue;
                line.Sort();
                for (int k = 0; k + 1 < line.Count; k += 2) Span(i % nx / Rays, i / nx / Rays, line[k], line[k + 1]);
            }
        }

        // Notes how high each of the lines goes through a triangle.
        void Cross(Vector3 a, Vector3 b, Vector3 c, List<float>[] crossings)
        {
            float area = ((b.x - a.x) * (c.z - a.z)) - ((c.x - a.x) * (b.z - a.z));
            if (area == 0f) return;
            int nx = Size.x * Rays, nz = Size.z * Rays;
            float step = Spacing / Rays;
            // (A little off, so that no line runs along an edge.)
            float x0 = Low.x + step * 0.50713f, z0 = Low.z + step * 0.49387f;
            int fromX = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.x, b.x, c.x) - x0) / step)), toX = Mathf.Min(nx - 1, Mathf.FloorToInt((Mathf.Max(a.x, b.x, c.x) - x0) / step));
            int fromZ = Mathf.Max(0, Mathf.CeilToInt((Mathf.Min(a.z, b.z, c.z) - z0) / step)), toZ = Mathf.Min(nz - 1, Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) - z0) / step));
            for (int z = fromZ; z <= toZ; z++)
                for (int x = fromX; x <= toX; x++)
                {
                    float px = x0 + x * step, pz = z0 + z * step;
                    float u = (((c.x - b.x) * (pz - b.z)) - ((px - b.x) * (c.z - b.z))) / area,
                        v = (((a.x - c.x) * (pz - c.z)) - ((px - c.x) * (a.z - c.z))) / area, w = 1f - u - v;
                    if (u < 0f || v < 0f || w < 0f) continue;
                    (crossings[x + nx * z] ??= new List<float>()).Add(a.y * u + b.y * v + c.y * w);
                }
        }

        void Span(int x, int z, float from, float to)
        {
            from = (from - Low.y) / Spacing; to = (to - Low.y) / Spacing;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(from)); y < Size.y && y < to; y++)
                Full[IndexOf(x, y, z)] += Mathf.Max(0f, Mathf.Min(to, y + 1) - Mathf.Max(from, y)) / (Rays * Rays);
        }
    }
}
