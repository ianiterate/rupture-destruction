// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Which pieces hold on to which.
    public static partial class Fracture
    {
        const int CornersOfAFace = 3;

        /// <summary>
        /// Which pieces share a face: their cut faces have at least three corners in common, or lie on one plane back to back
        /// (a web's pieces either side of a ray share no corners). Asked of the pieces as cut, before the cracks are opened.
        /// </summary>
        /// <param name="pieces">The pieces.</param>
        /// <param name="bounds">The box round all of them.</param>
        /// <returns>For each piece those that touch it.</returns>
        internal static List<int>[] Touching(List<MeshSlicer.Part> pieces, Bounds bounds)
        {
            var touching = new List<int>[pieces.Count];
            for (int i = 0; i < touching.Length; i++) touching[i] = new List<int>();
            void Pair(int a, int b)
            {
                touching[a].Add(b);
                touching[b].Add(a);
            }

            foreach (var ((a, b), corners) in new CornerGrid(pieces, Mathf.Max(1e-4f, bounds.size.magnitude * 2e-4f)).InBoth())
                if (corners.Count >= CornersOfAFace) Pair(a, b);
            foreach (var (a, b, _, _) in Links(pieces))
                if (!touching[a].Contains(b)) Pair(a, b);
            return touching;
        }

        // The corners of the pieces' cut faces, by the cell of space they are in.
        sealed class CornerGrid
        {
            readonly float cell;
            readonly Dictionary<Vector3Int, List<(int piece, Vector3 at)>> grid = new();

            internal CornerGrid(List<MeshSlicer.Part> pieces, float cell)
            {
                this.cell = cell;
                for (int i = 0; i < pieces.Count; i++)
                    foreach (var at in pieces[i].Inside)
                    {
                        var key = CellOf(at);
                        if (!grid.TryGetValue(key, out var here)) grid[key] = here = new List<(int, Vector3)>();
                        here.Add((i, at));
                    }
            }

            Vector3Int CellOf(Vector3 at) => new(Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.y / cell), Mathf.FloorToInt(at.z / cell));

            // The cell itself and those round it.
            static Vector3Int Around(Vector3Int key, int i) => key + new Vector3Int(i / 9 - 1, i / 3 % 3 - 1, i % 3 - 1);

            // For every two pieces with corners in the same place: those places.
            internal Dictionary<(int a, int b), HashSet<Vector3Int>> InBoth()
            {
                float near = cell * 0.5f;
                var shared = new Dictionary<(int a, int b), HashSet<Vector3Int>>();
                foreach (var (key, here) in grid)
                    foreach (var (a, at) in here)
                        for (int i = 0; i < 27; i++)
                        {
                            if (!grid.TryGetValue(Around(key, i), out var there)) continue;
                            foreach (var (b, other) in there)
                            {
                                if (b <= a || (at - other).sqrMagnitude > near * near) continue;
                                if (!shared.TryGetValue((a, b), out var corners)) shared[(a, b)] = corners = new HashSet<Vector3Int>();
                                corners.Add(CellOf((at + other) * 0.5f));
                            }
                        }

                return shared;
            }
        }
    }
}
