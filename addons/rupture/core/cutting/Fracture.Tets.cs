// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Tets: a grid of cubes, each in five tetrahedra.
    public static partial class Fracture
    {
        // The corners of a cube, and of the five tetrahedra it is split into. (Every other cube is mirrored, so their faces match.)
        static readonly Vector3Int[] CubeCorners = { new(0, 0, 0), new(1, 0, 0), new(1, 1, 0), new(0, 1, 0), new(0, 0, 1), new(1, 0, 1), new(1, 1, 1), new(0, 1, 1) };
        static readonly int[][] FiveTets = { new[] { 0, 1, 3, 4 }, new[] { 1, 2, 3, 6 }, new[] { 1, 4, 5, 6 }, new[] { 3, 4, 6, 7 }, new[] { 1, 3, 4, 6 } };

        /// <summary>
        /// Tetrahedral lattice: the bounds split into a grid of cubes, each cube into five tetrahedra
        /// (alternating so neighbours share faces), each tetrahedron clipped against the part. Vertices are
        /// jittered so the chips look organic rather than gridded.
        /// </summary>
        public static List<MeshSlicer.Part> Tets(MeshSlicer.Part part, Bounds b, int amount, System.Random rng, float minVolume)
        {
            using var run = CutRun.Begin(null, part);
            // Grid with roughly cubic cells, about amount/5 cubes in all.
            float vol = Mathf.Max(1e-6f, b.size.x * b.size.y * b.size.z);
            float cell = Mathf.Pow(vol / Mathf.Max(1f, amount / 5f), 1f / 3f);
            int nx = Mathf.Max(1, Mathf.RoundToInt(b.size.x / cell)), ny = Mathf.Max(1, Mathf.RoundToInt(b.size.y / cell)), nz = Mathf.Max(1, Mathf.RoundToInt(b.size.z / cell));
            var points = Jittered(b, new Vector3Int(nx, ny, nz), rng);
            var result = new List<MeshSlicer.Part>();
            var corners = new Vector3[CubeCorners.Length];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                    for (int k = 0; k < nz; k++)
                    {
                        bool mirrored = ((i + j + k) & 1) == 1;
                        for (int c = 0; c < corners.Length; c++)
                        {
                            var at = CubeCorners[c];
                            corners[c] = points[i + (mirrored ? 1 - at.x : at.x), j + at.y, k + at.z];
                        }
                        CutCube(part, corners, minVolume, result);
                    }

            return result;
        }

        static void CutCube(MeshSlicer.Part part, Vector3[] corners, float minVolume, List<MeshSlicer.Part> into)
        {
            foreach (var t in FiveTets)
            {
                var tet = ClipToTet(part, corners[t[0]], corners[t[1]], corners[t[2]], corners[t[3]]);
                if (tet != null && MeshSlicer.Volume(tet) >= minVolume) into.Add(tet);
            }
        }

        // The points of a lattice over a box, moved about: shared between neighbouring cubes, so the tets fill space exactly.
        static Vector3[,,] Jittered(Bounds b, Vector3Int cubes, System.Random rng)
        {
            Vector3 step = new(b.size.x / cubes.x, b.size.y / cubes.y, b.size.z / cubes.z);
            var points = new Vector3[cubes.x + 1, cubes.y + 1, cubes.z + 1];
            for (int i = 0; i <= cubes.x; i++)
                for (int j = 0; j <= cubes.y; j++)
                    for (int k = 0; k <= cubes.z; k++)
                    {
                        var at = new Vector3Int(i, j, k);
                        points[i, j, k] = b.min + Vector3.Scale(step, at) + Aside(at, cubes, step, rng);
                    }

            return points;
        }

        // Only inner points move: the outside of the lattice stays on the bounds.
        static Vector3 Aside(Vector3Int at, Vector3Int cubes, Vector3 step, System.Random rng)
        {
            var moved = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
                if (at[axis] > 0 && at[axis] < cubes[axis]) moved[axis] = ((float)rng.NextDouble() - 0.5f) * 0.4f * step[axis];
            return moved;
        }

        static MeshSlicer.Part ClipToTet(MeshSlicer.Part part, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var verts = new[] { a, b, c, d };
            Vector3 centre = (a + b + c + d) * 0.25f;
            int[][] faces = { new[] { 0, 1, 2 }, new[] { 0, 1, 3 }, new[] { 0, 2, 3 }, new[] { 1, 2, 3 } };
            var cell = part;
            foreach (var f in faces)
            {
                var plane = new Plane(verts[f[0]], verts[f[1]], verts[f[2]]);
                if (plane.GetSide(centre)) plane.Flip();          // normal points out of the tet
                Range(cell, plane, out float lo, out float hi);
                if (hi <= 1e-5f) continue;                        // wholly inside this face
                if (lo >= -1e-5f) return null;                    // wholly outside the tet
                if (!SliceRobust(ref cell, plane) && cell == null) return null;
            }
            return cell;
        }
    }
}
