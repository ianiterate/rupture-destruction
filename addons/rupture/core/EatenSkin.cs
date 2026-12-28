// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How the skin of a mesh draws back as it melts away from outside. How much of each place in the <see cref="DropGrid"/> is
    /// still solid makes a smooth field; each point of the skin goes inwards along it to where as much metal lies round it as
    /// at first. So flutes and edges stay sharp until the heat has taken them, and what has been eaten is smooth.
    /// </summary>
    sealed class EatenSkin : System.IDisposable
    {
        EatenJob job;
        readonly Vector3[] normals;
        readonly int[] cells;
        readonly Vector3[] within;
        int seen = -1;
        int goneBefore;

        /// <summary>Which points of the skin have nothing solid left under them.</summary>
        internal NativeArray<byte> Gone => job.gone;

        /// <summary>Initializes a new instance of the <see cref="EatenSkin"/> class.</summary>
        /// <param name="rest">The points of the skin at first, at their real size.</param>
        /// <param name="grid">The drops it melts into.</param>
        /// <param name="skin">What it draws back.</param>
        internal EatenSkin(NativeArray<Vector3> rest, DropGrid grid, ref SoftSkin.SkinJob skin)
        {
            int n = rest.Length;
            normals = skin.normal.ToArray(); cells = skin.cell.ToArray(); within = skin.within.ToArray();
            job = new EatenJob
            {
                size = grid.Size, low = grid.Low, spacing = grid.Spacing, full = new NativeArray<float>(grid.Full, Allocator.Persistent),
                from = rest, first = new NativeArray<Vector3>(normals, Allocator.Persistent), now = new NativeArray<Vector3>(rest, Allocator.Persistent), normal = skin.normal,
                level = new NativeArray<Vector2>(n, Allocator.Persistent), gone = new NativeArray<byte>(n, Allocator.Persistent), moved = new NativeArray<byte>(n, Allocator.Persistent),
            };
            for (int i = 0; i < n; i++)
            {
                float most = 0f;
                for (int k = 0; k <= 4; k++) most = Mathf.Max(most, Field(rest[i] - normals[i] * (grid.Spacing * 0.4f * k)));
                float own = Field(rest[i]);
                job.level[i] = new Vector2(own, Mathf.Max(own, Mathf.Min(0.5f, most * 0.6f)));
            }

            float Field(Vector3 p) => DropGrid.FullAt(job.full, job.size, job.low, job.spacing, p, out _);
        }

        /// <summary>Brings it to what is still solid now.</summary>
        /// <returns>Whether other points than before have nothing under them.</returns>
        internal bool Follow(MeltDrops drops, SoftLattice lattice, ref SoftSkin.SkinJob skin)
        {
            if (seen == drops.Eaten) return false;
            seen = drops.Eaten;
            NativeArray<float>.Copy(drops.Full, job.full);
            job.Schedule(job.from.Length, 128).Complete();
            int gone = 0;
            for (int i = 0; i < job.now.Length; i++)
            {
                gone += job.gone[i];
                if (job.gone[i] != 0 || job.moved[i] == 0) continue;
                // (It goes along with the cell it has drawn back into.)
                skin.cell[i] = lattice.LiveCellAt(job.now[i], out var inside);
                skin.within[i] = inside;
            }
            bool other = gone != goneBefore;
            goneBefore = gone;
            return other;
        }

        /// <summary>The whole skin again.</summary>
        internal void SetBack(ref SoftSkin.SkinJob skin)
        {
            job.now.CopyFrom(job.from);
            skin.normal.CopyFrom(normals); skin.cell.CopyFrom(cells); skin.within.CopyFrom(within);
            for (int i = 0; i < job.gone.Length; i++) job.gone[i] = job.moved[i] = 0;
            seen = -1;
            goneBefore = 0;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            job.full.Dispose(); job.first.Dispose(); job.now.Dispose(); job.level.Dispose(); job.gone.Dispose(); job.moved.Dispose();
        }

        [BurstCompile]
        struct EatenJob : IJobParallelFor
        {
            const int Tries = 4;
            const float AtMost = 0.4f;       // spacings in one try

            [ReadOnly] public NativeArray<float> full;
            [ReadOnly] public NativeArray<Vector3> from, first;
            [ReadOnly] public NativeArray<Vector2> level;        // how full it was round each point at first, and how full it is to be round it once it has been eaten
            public NativeArray<Vector3> now, normal;
            public NativeArray<byte> gone, moved;
            public Vector3Int size;
            public Vector3 low;
            public float spacing;

            public void Execute(int index)
            {
                if (gone[index] != 0) return;
                Vector3 p = now[index], slope = Vector3.zero;
                float there = 0f, wanted = 0f, eaten = 0f;
                for (int k = 0; k <= Tries; k++)
                {
                    eaten = Mathf.Clamp01((p - from[index]).magnitude / (spacing * 0.8f));
                    wanted = Mathf.Lerp(level[index].x, level[index].y, eaten);
                    there = DropGrid.FullAt(full, size, low, spacing, p, out slope);
                    float steep = slope.magnitude, missing = wanted - there;
                    if (k == Tries || missing < 0.01f || steep < 1e-3f) break;
                    p += slope * (Mathf.Min(AtMost, missing / steep) * spacing / steep);
                }
                if (there < wanted * 0.3f) { gone[index] = 1; return; }
                if ((p - now[index]).sqrMagnitude < 1e-12f) return;
                moved[index] = 1;
                now[index] = p;
                normal[index] = slope.sqrMagnitude > 1e-8f ? Vector3.Slerp(first[index], -slope.normalized, eaten).normalized : first[index];
            }
        }
    }
}
