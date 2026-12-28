// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Rupture.NativeRoom;

namespace Rupture
{
    /// <summary>
    /// The mesh that hangs in a <see cref="SoftLattice"/>: each of its points goes with the cell it lies in. Where it melts, it
    /// draws back over what is still solid (see <see cref="EatenSkin"/>).
    /// </summary>
    sealed class SoftSkin : System.IDisposable
    {
        /// <summary>The mesh as it is now, in the object's own space.</summary>
        internal Mesh Mesh { get; }

        SkinJob job;
        EatenSkin eaten;
        readonly List<int[]> triangles = new();

        /// <summary>Initializes a new instance of the <see cref="SoftSkin"/> class: a mesh hung in a grid.</summary>
        /// <param name="fine">The mesh, fine enough to bend. It is written to from now on.</param>
        /// <param name="scale">The object's scale.</param>
        /// <param name="lattice">The grid, laid round the mesh at its real size.</param>
        internal SoftSkin(Mesh fine, Vector3 scale, SoftLattice lattice)
        {
            Mesh = fine;
            Mesh.MarkDynamic();
            for (int sub = 0; sub < fine.subMeshCount; sub++) triangles.Add(fine.GetTriangles(sub));
            var vertices = fine.vertices; var normals = fine.normals;
            int n = vertices.Length;
            job = new SkinJob
            {
                cell = Room<int>(n), within = Room<Vector3>(n), normal = Room<Vector3>(n), rest = Room<Vector3>(n), gone = Room<byte>(n),
                outAt = Room<Vector3>(n), outNormal = Room<Vector3>(n), outHeat = Room<Vector4>(n), outBox = Room<Vector3>(2),
                corners = lattice.corners, at = new NativeArray<Vector3>(lattice.at, Allocator.Persistent), heat = new NativeArray<float>(lattice.heat, Allocator.Persistent), size = lattice.Cell, scale = scale,
            };
            for (int i = 0; i < n; i++)
            {
                job.rest[i] = Vector3.Scale(vertices[i], scale);
                job.cell[i] = lattice.CellAt(job.rest[i], out var inside);
                job.within[i] = inside;
                job.normal[i] = new Vector3(normals[i].x / scale.x, normals[i].y / scale.y, normals[i].z / scale.z).normalized;
            }
        }

        /// <summary>Takes over where the grid is now, and what of it has melted. (The grid itself may be at its next step when the mesh is drawn.)</summary>
        internal void Take(SoftLattice lattice, MeltDrops drops)
        {
            lattice.Finish();
            NativeArray<Vector3>.Copy(lattice.at, job.at);
            NativeArray<float>.Copy(lattice.heat, job.heat);
            if (drops == null || drops.SolidShare > 0.99999f) return;
            eaten ??= new EatenSkin(job.rest, drops.Grid, ref job);
            if (!eaten.Follow(drops, lattice, ref job)) return;
            job.gone.CopyFrom(eaten.Gone);
            var left = new List<int>();
            for (int sub = 0; sub < triangles.Count; sub++)
            {
                left.Clear();
                var all = triangles[sub];
                for (int t = 0; t < all.Length; t += 3)
                {
                    if (job.gone[all[t]] + job.gone[all[t + 1]] + job.gone[all[t + 2]] > 0) continue;
                    left.Add(all[t]); left.Add(all[t + 1]); left.Add(all[t + 2]);
                }
                Mesh.SetTriangles(left, sub, false);
            }
        }

        /// <summary>The whole mesh again, as it was at first.</summary>
        internal void SetBack(SoftLattice lattice)
        {
            if (eaten != null)
            {
                eaten.SetBack(ref job);
                job.gone.CopyFrom(eaten.Gone);
                for (int sub = 0; sub < triangles.Count; sub++) Mesh.SetTriangles(triangles[sub], sub, false);
            }
            Take(lattice, null);
            Follow();
        }

        /// <summary>Brings the mesh to where the grid was when it was last taken over.</summary>
        internal void Follow()
        {
            job.Run();
            Mesh.SetVertices(job.outAt);
            Mesh.SetNormals(job.outNormal);
            Mesh.SetUVs(HeatGlow.Channel, job.outHeat);
            var box = default(Bounds);
            box.SetMinMax(job.outBox[0], job.outBox[1]);
            Mesh.bounds = box;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (!job.cell.IsCreated) return;
            eaten?.Dispose(); job.cell.Dispose(); job.within.Dispose(); job.normal.Dispose(); job.rest.Dispose();
            job.gone.Dispose(); job.at.Dispose(); job.heat.Dispose(); job.outAt.Dispose(); job.outNormal.Dispose();
            job.outHeat.Dispose(); job.outBox.Dispose();
        }

        /// <summary>Puts every point of the skin where its cell has taken it.</summary>
        [BurstCompile]
        internal struct SkinJob : IJob
        {
            [ReadOnly] public NativeArray<int> corners;
            [ReadOnly] public NativeArray<Vector3> at, rest;
            [ReadOnly] public NativeArray<float> heat;
            [ReadOnly] public NativeArray<byte> gone;
            public NativeArray<int> cell;
            public NativeArray<Vector3> within, normal;
            [WriteOnly] public NativeArray<Vector3> outAt, outNormal, outBox;
            [WriteOnly] public NativeArray<Vector4> outHeat;
            public Vector3 size, scale;

            public void Execute()
            {
                Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
                for (int i = 0; i < cell.Length; i++)
                {
                    if (gone[i] != 0) continue;
                    Vector3 p = Place(i);
                    low = Vector3.Min(low, p); high = Vector3.Max(high, p);
                }
                if (low.x > high.x) low = high = Vector3.zero;
                outBox[0] = low; outBox[1] = high;
                for (int i = 0; i < cell.Length; i++) if (gone[i] != 0) outAt[i] = low;
            }

            Vector3 Place(int i)
            {
                Vector3 w = within[i], p = Vector3.zero, dx = Vector3.zero, dy = Vector3.zero, dz = Vector3.zero;
                float hot = 0f;
                for (int k = 0; k < 8; k++)
                {
                    int c = corners[cell[i] * 8 + k];
                    float x = (k & 1) != 0 ? w.x : 1f - w.x, y = (k & 2) != 0 ? w.y : 1f - w.y, z = (k & 4) != 0 ? w.z : 1f - w.z;
                    Vector3 a = at[c];
                    p += a * (x * y * z);
                    hot += heat[c] * (x * y * z);
                    dx += a * (((k & 1) != 0 ? 1f : -1f) * y * z / size.x);
                    dy += a * (((k & 2) != 0 ? 1f : -1f) * x * z / size.y);
                    dz += a * (((k & 4) != 0 ? 1f : -1f) * x * y / size.z);
                }
                // A face turns and shears with its cell: its normal by the cofactors of how the cell has changed.
                Vector3 n = normal[i];
                n = Vector3.Cross(dy, dz) * n.x + Vector3.Cross(dz, dx) * n.y + Vector3.Cross(dx, dy) * n.z;
                n = new Vector3(n.x * scale.x, n.y * scale.y, n.z * scale.z);
                p = new Vector3(p.x / scale.x, p.y / scale.y, p.z / scale.z);
                outAt[i] = p;
                outNormal[i] = Vector3.Dot(n, n) > 1e-12f ? n.normalized : normal[i];
                // (Where it lay at first goes along, so that the crust drawn on it stays in its place.)
                outHeat[i] = new Vector4 { x = hot, y = rest[i].x, z = rest[i].y, w = rest[i].z };
                return p;
            }
        }
    }
}
