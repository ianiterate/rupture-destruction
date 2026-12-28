// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    // A cut can leave a piece that shares no face with any other. Nothing would hold it, so it is joined to the nearest.
    public static partial class StructureBaker
    {
        /// <summary>Links every group of pieces that hangs together by itself to the piece nearest to it, until all of the shape is one.</summary>
        internal static void LinkLoose(BakedShape shape, List<BakedLink> links, float tensile, float scale)
        {
            var pieces = shape.pieces;
            if (pieces.Length < 2) return;
            var joined = new Joined(pieces.Length);
            foreach (var l in links) joined.Join(l.a, l.b);
            while (true)
            {
                int loose = Lightest(pieces, joined);
                if (loose < 0) return;
                var (a, b, at) = NearestPair(shape, joined, loose);
                float area = Facing(pieces[a], pieces[b]) * scale;
                links.Add(new BakedLink { a = Mathf.Min(a, b), b = Mathf.Max(a, b), area = area, point = at, strength = area * tensile });
                joined.Join(a, b);
            }
        }

        // The group with the least in it; -1 when there is only one.
        static int Lightest(BakedPiece[] pieces, Joined joined)
        {
            var volume = new float[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) volume[joined.GroupOf(i)] += pieces[i].volume;
            int groups = 0, least = -1;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (joined.GroupOf(i) != i) continue;
                groups++;
                if (least < 0 || volume[i] < volume[least]) least = i;
            }
            return groups > 1 ? least : -1;
        }

        // The piece of a group and the piece outside it whose surfaces are nearest to each other, and the place between them.
        static (int a, int b, Vector3 at) NearestPair(BakedShape shape, Joined joined, int group)
        {
            var search = new PairSearch(shape);
            for (int a = 0; a < joined.Count; a++)
            {
                if (joined.GroupOf(a) != group) continue;
                for (int b = 0; b < joined.Count; b++) if (joined.GroupOf(b) != group) search.Look(a, b);
            }
            return search.found;
        }

        // Which two pieces of a shape, of those looked at, are nearest to each other.
        sealed class PairSearch
        {
            readonly BakedShape shape;
            readonly Surface surface;
            float best = float.MaxValue;      // the squared distance between them
            internal (int a, int b, Vector3 at) found = (-1, -1, default);

            internal PairSearch(BakedShape shape)
            {
                this.shape = shape;
                surface = SurfaceOf(shape.pieceMesh);
            }

            internal void Look(int a, int b)
            {
                if (found.a >= 0 && GapBetween(shape.pieces[a].bounds, shape.pieces[b].bounds) >= best) return;
                if (found.a < 0) found = (a, b, (shape.pieces[a].centre + shape.pieces[b].centre) * 0.5f);
                bool nearer = Between(a, b);
                if (Between(b, a) || nearer) found = (a, b, found.at);
            }

            // From the corners of one to the faces of the other.
            bool Between(int from, int to)
            {
                bool nearer = FromSide(shape.pieces[from].subMeshSurface, to);
                return FromSide(shape.pieces[from].subMeshInside, to) || nearer;
            }

            bool FromSide(int side, int to)
            {
                if (side < 0) return false;
                bool nearer = false;
                foreach (int corner in surface.triangles[side])
                {
                    Vector3 p = surface.corners[corner], closest = default;
                    if (!Nearer(surface, shape.pieces[to], p, ref best, ref closest)) continue;
                    found.at = (p + closest) * 0.5f;
                    nearer = true;
                }
                return nearer;
            }
        }

        // The squared distance between two boxes.
        static float GapBetween(Bounds a, Bounds b)
        {
            Vector3 gap = Vector3.Max(Vector3.zero, Vector3.Max(a.min - b.max, b.min - a.max));
            return gap.sqrMagnitude;
        }

        // About how much of two pieces faces each other, m2: what their boxes have in common across the way they lie apart, and never more than half a side of the smaller.
        static float Facing(BakedPiece a, BakedPiece b)
        {
            Vector3 common = Vector3.Min(a.bounds.max, b.bounds.max) - Vector3.Max(a.bounds.min, b.bounds.min);
            int across = Geometry.Thinnest(common);
            float area = 1f;
            for (int k = 0; k < 3; k++) if (k != across) area *= Mathf.Max(0.01f, common[k]);
            return Mathf.Max(1e-4f, Mathf.Min(area, 0.5f * Mathf.Pow(Mathf.Min(a.volume, b.volume), 2f / 3f)));
        }
    }
}
