// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// What is still solid of a half molten mesh, as a new closed mesh without folds, to be broken: the skin that is drawn has
    /// drawn back over itself, and cannot be cut. Its edges are a little rounder than they are drawn. (A surface net.)
    /// </summary>
    static class SolidMesh
    {
        const float Finer = 0.7f;            // of the drops' spacing: a step of the grid it is made on

        /// <summary>Makes it, in the space of the object. Null if there is too little left.</summary>
        internal static Mesh Of(DropGrid grid, NativeArray<float> full, SoftLattice lattice, Vector3 scale)
        {
            var net = new Net(grid, full);
            if (!net.FindLevel()) return null;
            net.PlacePoints(lattice, scale);
            net.JoinPoints();
            return net.ToMesh();
        }

        // How solid it is, asked on a finer grid than the drops lie on: a point of the mesh in every cell the surface runs through.
        sealed class Net
        {
            readonly DropGrid grid;
            readonly NativeArray<float> full;
            readonly float step;
            readonly Vector3Int n;           // how many steps along each side
            readonly float[] field;          // how solid it is at each
            readonly int[] number;           // which point lies in each cell, or -1
            readonly List<Vector3> points = new(), normals = new();
            readonly List<Vector2> uvs = new();
            readonly List<int> corners = new();
            float level;                     // the surface runs where it is this solid

            internal Net(DropGrid grid, NativeArray<float> full)
            {
                this.grid = grid;
                this.full = full;
                step = grid.Spacing * Finer;
                Vector3 all = (Vector3)grid.Size * grid.Spacing;
                n = Vector3Int.CeilToInt(all / step) + Vector3Int.one * 2;
                field = new float[n.x * n.y * n.z];
                number = new int[field.Length];
                for (int i = 0; i < field.Length; i++) field[i] = DropGrid.FullAt(full, grid.Size, grid.Low, grid.Spacing, Place(i), out _);
            }

            Vector3Int Cell(int i) => new(i % n.x, i / n.x % n.y, i / (n.x * n.y));

            Vector3 Place(int i) => grid.Low + (Cell(i) - Vector3.one * 0.5f) * step;

            // Where the surface is to run for as much to lie inside it as is still solid. False: that is too little to make anything of.
            internal bool FindLevel()
            {
                float solid = 0f;
                foreach (float one in full) solid += one;
                int inside = Mathf.RoundToInt(solid * Mathf.Pow(grid.Spacing / step, 3f));
                if (inside < 4) return false;
                var sorted = (float[])field.Clone();
                System.Array.Sort(sorted);
                level = Mathf.Clamp(sorted[Mathf.Max(0, sorted.Length - inside)], 0.05f, 0.6f);
                return true;
            }

            internal void PlacePoints(SoftLattice lattice, Vector3 scale)
            {
                for (int i = 0; i < field.Length; i++)
                {
                    var cell = Cell(i);
                    bool last = cell.x == n.x - 1 || cell.y == n.y - 1 || cell.z == n.z - 1;
                    if (last || !Crosses(i, out var within)) { number[i] = -1; continue; }
                    number[i] = points.Count;
                    Vector3 rest = Place(i) + within * step;
                    DropGrid.FullAt(full, grid.Size, grid.Low, grid.Spacing, rest, out var slope);
                    Vector3 now = lattice.Now(rest);
                    points.Add(new Vector3(now.x / scale.x, now.y / scale.y, now.z / scale.z));
                    normals.Add(slope.sqrMagnitude > 1e-10f ? -slope.normalized : Vector3.up);
                    bool flat = Mathf.Abs(slope.y) > Mathf.Max(Mathf.Abs(slope.x), Mathf.Abs(slope.z));
                    uvs.Add(flat ? new Vector2(rest.x, rest.z) : new Vector2(rest.x + rest.z, rest.y));
                }
            }

            // Whether the surface runs through a cell, and where: the middle of where it crosses the cell's edges.
            bool Crosses(int i, out Vector3 within)
            {
                within = Vector3.zero;
                int count = 0;
                for (int k = 0; k < 8; k++)
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if ((k >> axis & 1) != 0) continue;
                        float from = AtCorner(i, k), to = AtCorner(i, k | 1 << axis);
                        if (from >= level == to >= level) continue;
                        var at = new Vector3(k & 1, k >> 1 & 1, k >> 2);
                        at[axis] = (level - from) / (to - from);
                        within += at;
                        count++;
                    }

                if (count > 0) within /= count;
                return count > 0;
            }

            float AtCorner(int i, int k) => field[i + (k & 1) + n.x * ((k >> 1 & 1) + n.y * (k >> 2))];

            // Two triangles for every edge of the grid that the surface crosses, between the points of the four cells round it.
            internal void JoinPoints()
            {
                for (int i = 0; i < field.Length; i++)
                {
                    var cell = Cell(i);
                    for (int axis = 0; axis < 3; axis++)
                    {
                        int u = (axis + 1) % 3, v = (axis + 2) % 3;
                        if (cell[axis] < n[axis] - 1 && cell[u] > 0 && cell[v] > 0) JoinAcross(i, axis, u, v);
                    }
                }
            }

            void JoinAcross(int i, int axis, int u, int v)
            {
                var on = new Vector3Int(1, n.x, n.x * n.y);
                bool here = field[i] >= level;
                if (here == field[i + on[axis]] >= level) return;
                int a = number[i], b = number[i - on[u]], c = number[i - on[u] - on[v]], d = number[i - on[v]];
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                if (here) { Put(a, b, c); Put(a, c, d); }
                else { Put(a, c, b); Put(a, d, c); }
            }

            void Put(int one, int two, int three) { corners.Add(one); corners.Add(two); corners.Add(three); }

            internal Mesh ToMesh()
            {
                if (corners.Count < 12) return null;
                var mesh = new Mesh { name = "Solid rest", indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(corners, 0);
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
