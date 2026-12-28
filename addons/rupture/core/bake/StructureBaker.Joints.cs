// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    // The links between elements: each joint is shared out over the pairs of pieces that meet across it.
    public static partial class StructureBaker
    {
        const float Grain = 0.05f;             // m: how closely a surface is looked at where a joint is searched for
        const int MostSamples = 4000;          // of one surface: a large one is looked at less closely

        static List<BakedLink> Join(IList<BakeJoint> joints, Draft draft)
        {
            var links = new List<BakedLink>();
            var share = new Shares();
            foreach (var j in joints)
            {
                share.Clear();
                float whole = j.area;
                ShareWhereItBears(j, draft, share);
                // None of them bears there: a pane in an opening, whose middle is where the wall is not. Look where their surfaces are.
                if (share.total <= 0f)
                {
                    foreach (var (pair, area, p) in j.b >= 0 ? Meeting(draft.elements[j.a], draft.elements[j.b], draft.shapes) : Standing(draft.elements[j.a], draft.shapes, j)) share.Count(pair, area, p);
                    whole = Mathf.Min(whole, share.total);
                }
                if (share.total <= 0f) continue;
                float tensile = draft.from[j.a].material.tensile;
                if (j.b >= 0) tensile = Mathf.Min(tensile, draft.from[j.b].material.tensile);
                share.AddTo(links, whole, tensile);
            }
            return links;
        }

        // The pairs of pieces one joint is shared out over: how much of it each pair gets, and the middle of where they meet.
        sealed class Shares
        {
            readonly Dictionary<(int a, int b), (float weight, Vector3 sum)> pairs = new();
            public float total;

            public void Clear() { pairs.Clear(); total = 0f; }

            public void Count((int, int) pair, float weight, Vector3 at)
            {
                pairs.TryGetValue(pair, out var e);
                pairs[pair] = (e.weight + weight, e.sum + at * weight);
                total += weight;
            }

            public void AddTo(List<BakedLink> links, float whole, float tensile)
            {
                foreach (var kv in pairs)
                {
                    float area = whole * kv.Value.weight / total;
                    links.Add(new BakedLink { a = kv.Key.a, b = kv.Key.b, area = area, point = kv.Value.sum / kv.Value.weight, strength = area * tensile });
                }
            }
        }

        static void ShareWhereItBears(BakeJoint j, Draft draft, Shares share)
        {
            foreach (var p in Samples(j))
            {
                int a = PieceAt(draft.elements[j.a], draft.shapes, p);
                int b = j.b >= 0 ? PieceAt(draft.elements[j.b], draft.shapes, p) : -1;
                if (a >= 0 && (b >= 0 || j.b < 0)) share.Count((a, b), 1f, p);
            }
        }

        static IEnumerable<Vector3> Samples(BakeJoint j)
        {
            Vector3 e1 = Vector3.zero, e2 = Vector3.zero;
            int axes = 0;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(j.extent[k]) < 1e-4f) continue;
                var v = Vector3.zero; v[k] = j.extent[k] * 2f;
                if (axes++ == 0) e1 = v; else e2 = v;
            }
            for (int a = 0; a < 5; a++)
                for (int b = 0; b < 5; b++)
                    yield return j.point + e1 * ((a + 0.5f) / 5f - 0.5f) + e2 * ((b + 0.5f) / 5f - 0.5f);
        }

        // Where the surface of the smaller of two elements lies against the larger, bit by bit: the pieces, the area, the place.
        static List<((int, int) pair, float area, Vector3 at)> Meeting(BakedElement a, BakedElement b, List<BakedShape> shapes)
        {
            bool swapped = Geometry.Volume(a.bounds) > Geometry.Volume(b.bounds);
            var (small, large) = swapped ? (b, a) : (a, b);
            var facing = new List<((int, int), float, Vector3)>();
            var any = new List<((int, int), float, Vector3)>();
            var reach = large.bounds;
            reach.Expand(Touching * 2f);
            var toLarge = large.toStructure.inverse;
            foreach (var (piece, area, p, normal) in Skin(small, shapes, reach))
            {
                int other = NearestPiece(large, shapes, toLarge.MultiplyPoint3x4(p), out var closest);
                if (other < 0) continue;
                Vector3 way = large.toStructure.MultiplyPoint3x4(closest) - p;
                float far = way.magnitude;
                var found = (swapped ? (other, piece) : (piece, other), area, p + way * 0.5f);
                any.Add(found);
                // (The edge of a pane looks at the reveal; its front, just as near to it at the rim, looks past it.)
                if (far < 5e-3f || Vector3.Dot(normal, way) > 0.5f * far) facing.Add(found);
            }
            return facing.Count > 0 ? facing : any;
        }

        // Where an element's underside lies on the ground.
        static List<((int, int) pair, float area, Vector3 at)> Standing(BakedElement element, List<BakedShape> shapes, BakeJoint j)
        {
            var found = new List<((int, int), float, Vector3)>();
            var reach = new Bounds(j.point, (j.extent + Vector3.one * Touching) * 2f);
            foreach (var (piece, area, p, normal) in Skin(element, shapes, reach))
                if (normal.y < -0.5f && reach.Contains(p)) found.Add(((piece, -1), area, p));
            return found;
        }

        // An element's outer surface within reach of a box, in bits no larger than the grain: whose piece, its area, middle and the way it looks.
        static List<(int piece, float area, Vector3 at, Vector3 normal)> Skin(BakedElement element, List<BakedShape> shapes, Bounds reach)
        {
            var bits = new List<(int, float, Vector3, Vector3)>();
            if (!shapes[element.shape].pieceMesh) return bits;
            var open = new Stack<(int piece, Vector3 a, Vector3 b, Vector3 c)>(SkinWithin(element, shapes[element.shape], reach, out float grain));
            while (open.Count > 0)
            {
                var (piece, a, b, c) = open.Pop();
                if (!Reached(reach, a, b, c)) continue;
                float ab = (b - a).sqrMagnitude, bc = (c - b).sqrMagnitude, ca = (a - c).sqrMagnitude;
                float longest = Mathf.Max(ab, Mathf.Max(bc, ca));
                if (longest <= grain * grain)
                {
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude > 1e-16f) bits.Add((piece, n.magnitude * 0.5f, (a + b + c) / 3f, n.normalized));
                    continue;
                }
                // Halved across its longest side.
                if (longest > ab) (a, b, c) = longest > bc ? (c, a, b) : (b, c, a);
                Vector3 middle = (a + b) * 0.5f;
                open.Push((piece, a, middle, c));
                open.Push((piece, middle, b, c));
            }
            return bits;
        }

        // Its triangles that come within reach, each with its piece. (grain: how closely they are worth looking at.)
        static List<(int piece, Vector3 a, Vector3 b, Vector3 c)> SkinWithin(BakedElement element, BakedShape shape, Bounds reach, out float grain)
        {
            var surface = SurfaceOf(shape.pieceMesh);
            var near = new List<(int, Vector3, Vector3, Vector3)>();
            float all = 0f;
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                int sub = shape.pieces[k].subMeshSurface;
                if (sub < 0) continue;
                var t = surface.triangles[sub];
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = At(t[i]), b = At(t[i + 1]), c = At(t[i + 2]);
                    if (!Reached(reach, a, b, c)) continue;
                    near.Add((element.firstPiece + k, a, b, c));
                    all += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                }
            }
            grain = Mathf.Max(Grain, Mathf.Sqrt(all / MostSamples));
            return near;

            Vector3 At(int corner) => element.toStructure.MultiplyPoint3x4(surface.corners[corner]);
        }

        static bool Reached(Bounds reach, Vector3 a, Vector3 b, Vector3 c)
        {
            var box = new Bounds(a, Vector3.zero);
            box.Encapsulate(b); box.Encapsulate(c);
            return box.Intersects(reach);
        }

        // The piece whose surface is nearest to a point in the shape's space, within reach of a joint; -1 when none is.
        static int NearestPiece(BakedElement element, List<BakedShape> shapes, Vector3 local, out Vector3 closest)
        {
            var shape = shapes[element.shape];
            closest = default;
            if (!shape.pieceMesh) return -1;
            var surface = SurfaceOf(shape.pieceMesh);
            float best = Touching * Touching;
            int found = -1;
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                var piece = shape.pieces[k];
                if (piece.bounds.SqrDistance(local) >= best) continue;
                if (Nearer(surface, piece, local, ref best, ref closest)) found = element.firstPiece + k;
            }
            return found;
        }

        // The same for both sides of a piece: its outer surface and its inside.
        static bool Nearer(Surface surface, BakedPiece piece, Vector3 p, ref float best, ref Vector3 closest)
        {
            bool outer = Closer(surface, piece.subMeshSurface, p, ref best, ref closest);
            bool inner = Closer(surface, piece.subMeshInside, p, ref best, ref closest);
            return outer || inner;
        }

        // Whether a sub-mesh comes nearer to a point than the best so far (a squared distance), and where.
        static bool Closer(Surface surface, int sub, Vector3 p, ref float best, ref Vector3 closest)
        {
            if (sub < 0 || sub >= surface.triangles.Length) return false;
            var t = surface.triangles[sub];
            bool nearer = false;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 c = Geometry.Closest(p, surface.corners[t[i]], surface.corners[t[i + 1]], surface.corners[t[i + 2]]);
                float d = (c - p).sqrMagnitude;
                if (d >= best) continue;
                best = d; closest = c; nearer = true;
            }
            return nearer;
        }
    }
}
