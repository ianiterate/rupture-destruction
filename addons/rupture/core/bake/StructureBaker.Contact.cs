// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    // Which piece of an element a joint bears on at a point: judged by the piece's own surface, not by its box.
    public static partial class StructureBaker
    {
        // How near a piece's surface must be to a point of a joint to count as touching it there, m.
        const float Touching = 0.06f;

        // A shape's piece mesh, read once: its corners, and the triangles of each sub-mesh.
        sealed class Surface
        {
            public Vector3[] corners;
            public int[][] triangles;
        }

        static readonly Dictionary<Mesh, Surface> surfaces = new();

        static Surface SurfaceOf(Mesh mesh)
        {
            if (surfaces.TryGetValue(mesh, out var surface)) return surface;
            surface = new Surface { corners = mesh.vertices, triangles = new int[mesh.subMeshCount][] };
            for (int sub = 0; sub < surface.triangles.Length; sub++) surface.triangles[sub] = mesh.GetTriangles(sub);
            return surfaces[mesh] = surface;
        }

        /// <summary>
        /// The piece of an element that touches a point of the building (its global index), or -1 when none
        /// does: the one whose surface is nearest, within <see cref="Touching"/>. A piece whose box holds the
        /// point but whose surface is further off (an opening, a corner cut away) does not touch it.
        /// </summary>
        static int PieceAt(BakedElement element, List<BakedShape> shapes, Vector3 point)
        {
            var shape = shapes[element.shape];
            Vector3 local = element.toStructure.inverse.MultiplyPoint3x4(point);
            var surface = shape.pieceMesh ? SurfaceOf(shape.pieceMesh) : null;
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < shape.pieces.Length; i++)
            {
                var piece = shape.pieces[i];
                var b = piece.bounds;
                b.Expand(Touching);
                if (!b.Contains(local)) continue;
                // Without a mesh to measure (nothing was cut), its box is all there is to go by.
                float d = (piece.centre - local).sqrMagnitude;
                if (surface != null)
                {
                    d = Mathf.Min(Nearest(surface, piece.subMeshSurface, local), Nearest(surface, piece.subMeshInside, local));
                    if (d > Touching * Touching) continue;
                }
                if (d < bestD) { bestD = d; best = i; }
            }
            return best < 0 ? -1 : element.firstPiece + best;
        }

        // Forgets the meshes read for a bake: they are that bake's own.
        static void ForgetSurfaces() => surfaces.Clear();

        // The squared distance from a point to the nearest triangle of a sub-mesh.
        static float Nearest(Surface surface, int sub, Vector3 p)
        {
            if (sub < 0 || sub >= surface.triangles.Length) return float.MaxValue;
            var t = surface.triangles[sub];
            float best = float.MaxValue;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                float d = (Geometry.Closest(p, surface.corners[t[i]], surface.corners[t[i + 1]], surface.corners[t[i + 2]]) - p).sqrMagnitude;
                if (d < best) best = d;
            }
            return best;
        }
    }
}
