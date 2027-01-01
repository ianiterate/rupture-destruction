// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Small sums about boxes, cells and triangles that several parts of Rupture need.</summary>
    static class Geometry
    {
        /// <summary>A vector with none of its parts below zero.</summary>
        /// <param name="v">The vector.</param>
        /// <returns>The same one with each part's sign taken off.</returns>
        internal static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>How far a point is from a box, squared; within more than one, the one whose middle is nearer comes first.</summary>
        /// <param name="box">The box.</param>
        /// <param name="at">The point.</param>
        /// <returns>A number to compare with that of other boxes.</returns>
        internal static float AwayFrom(Bounds box, Vector3 at) => box.SqrDistance(at) + ((box.center - at).sqrMagnitude * 1e-3f);

        /// <summary>Two directions at right angles to one and to each other.</summary>
        /// <param name="n">The one: any direction, of length 1.</param>
        /// <returns>The two, of length 1.</returns>
        internal static (Vector3 u, Vector3 v) Sideways(Vector3 n)
        {
            Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            return (u, Vector3.Cross(n, u));
        }

        /// <summary>A corner of the box that reaches 1 from zero every way.</summary>
        /// <param name="i">Which of the eight, from 0.</param>
        /// <returns>Where it is: 1 or -1 along each axis.</returns>
        internal static Vector3 Corner(int i) => new((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1);

        /// <summary>A corner of a box.</summary>
        /// <param name="box">The box.</param>
        /// <param name="i">Which of the eight, from 0.</param>
        /// <returns>Where it is.</returns>
        internal static Vector3 Corner(Bounds box, int i) => box.center + Vector3.Scale(box.extents, Corner(i));

        /// <summary>The box round a box that is seen from another space.</summary>
        /// <param name="box">The box, in its own space.</param>
        /// <param name="to">From its space to the other.</param>
        /// <returns>The smallest box along the other space's axes that holds it.</returns>
        internal static Bounds Seen(Bounds box, Matrix4x4 to)
        {
            var seen = new Bounds(to.MultiplyPoint3x4(box.center), Vector3.zero);
            for (int i = 0; i < 8; i++) seen.Encapsulate(to.MultiplyPoint3x4(Corner(box, i)));
            return seen;
        }

        /// <summary>The axis, or its opposite, that is nearest to a direction.</summary>
        internal static Vector3 NearestAxis(Vector3 way)
        {
            float x = Mathf.Abs(way.x), y = Mathf.Abs(way.y), z = Mathf.Abs(way.z);
            if (y >= x && y >= z) return new Vector3(0f, way.y < 0f ? -1f : 1f, 0f);
            return x >= z ? new Vector3(way.x < 0f ? -1f : 1f, 0f, 0f) : new Vector3(0f, 0f, way.z < 0f ? -1f : 1f);
        }

        /// <summary>
        /// The box round a box carried across a matrix, as <see cref="Seen"/>, from its half edges and not from its corners. (The two
        /// may differ in the last digit, and how a building comes down hangs on that: neither can stand in for the other.)
        /// </summary>
        /// <param name="box">The box, in its own space.</param>
        /// <param name="to">From its space to the other.</param>
        /// <returns>The smallest box along the other space's axes that holds it.</returns>
        internal static Bounds Across(Bounds box, Matrix4x4 to)
        {
            Vector3 c = to.MultiplyPoint3x4(box.center), e = box.extents;
            Vector3 x = to.MultiplyVector(new Vector3(e.x, 0, 0)), y = to.MultiplyVector(new Vector3(0, e.y, 0)), z = to.MultiplyVector(new Vector3(0, 0, e.z));
            Vector3 ext = new(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(c, ext * 2f);
        }

        /// <summary>The axis along which a box is thinnest.</summary>
        /// <param name="size">Its size.</param>
        /// <returns>0, 1 or 2 for x, y or z: of two alike, the first.</returns>
        internal static int Thinnest(Vector3 size) => size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;

        /// <summary>The axis along which a box is longest.</summary>
        /// <param name="size">Its size.</param>
        /// <returns>0, 1 or 2 for x, y or z: of two alike, the first.</returns>
        internal static int Longest(Vector3 size) => size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;

        /// <summary>A box at another size.</summary>
        /// <param name="box">The box.</param>
        /// <param name="scale">How many times as large along each axis, below zero to mirror it.</param>
        /// <returns>The box, no side of it below zero.</returns>
        internal static Bounds Scaled(Bounds box, Vector3 scale) =>
            new(Vector3.Scale(box.center, scale), Abs(Vector3.Scale(box.size, scale)));

        /// <summary>How big a box is.</summary>
        /// <param name="box">The box.</param>
        /// <returns>Its volume.</returns>
        internal static float Volume(Bounds box) => box.size.x * box.size.y * box.size.z;

        /// <summary>How much one corner of a cell counts at a place in the cell: the eight of them add up to 1.</summary>
        /// <param name="within">The place, from 0 to 1 along each side.</param>
        /// <param name="corner">Which of the eight, from 0.</param>
        /// <returns>Its share.</returns>
        internal static float Share(Vector3 within, int corner) =>
            ((corner & 1) != 0 ? within.x : 1f - within.x) * ((corner & 2) != 0 ? within.y : 1f - within.y) * ((corner & 4) != 0 ? within.z : 1f - within.z);

        /// <summary>The point of a triangle nearest to a point.</summary>
        /// <param name="p">The point.</param>
        /// <param name="a">The triangle's first corner.</param>
        /// <param name="b">Its second.</param>
        /// <param name="c">Its third.</param>
        /// <returns>A point of the triangle: inside it, on an edge or at a corner.</returns>
        internal static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / Mathf.Max(1e-20f, d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / Mathf.Max(1e-20f, d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / Mathf.Max(1e-20f, d4 - d3 + (d5 - d6)));
            float all = va + vb + vc;
            return all > 1e-30f ? a + ab * (vb / all) + ac * (vc / all) : a;
        }

        /// <summary>The point nearest to a point of the smallest solid without hollows round some corners.</summary>
        /// <param name="p">The point.</param>
        /// <param name="corners">Where the corners are kept.</param>
        /// <param name="first">The first of them.</param>
        /// <param name="count">How many follow each other, 1 or more.</param>
        /// <param name="scale">What they are stretched by.</param>
        /// <returns>The point itself if it is inside.</returns>
        internal static Vector3 ClosestOfHull(Vector3 p, Vector3[] corners, int first, int count, Vector3 scale)
        {
            // Nearer and nearer: each time with the corner that is furthest the way the point lies, of what the last ones span.
            Vector3 a = Vector3.Scale(corners[first], scale), b = a, c = a, best = a;
            for (int turn = 0; turn < 24; turn++)
            {
                Vector3 to = p - best, d = best;
                float far = Vector3.Dot(to, best);
                for (int i = first; i < first + count; i++)
                {
                    Vector3 corner = Vector3.Scale(corners[i], scale);
                    float along = Vector3.Dot(to, corner);
                    if (along > far) (far, d) = (along, corner);
                }

                if (far - Vector3.Dot(to, best) <= 1e-6f * (1e-3f + to.magnitude)) break;
                if (Between(p, a, b, c, d) && Between(p, a, b, d, c) && Between(p, a, c, d, b) && Between(p, b, c, d, a)) return p;
                // (What was best is a point of the last three: with the new corner one of three sides is nearer. The new one stands
                // in the middle of each: the two others may still be the same corner.)
                Vector3 one = Closest(p, a, d, b), two = Closest(p, a, d, c), three = Closest(p, b, d, c);
                float nearOne = (one - p).sqrMagnitude, nearTwo = (two - p).sqrMagnitude, nearThree = (three - p).sqrMagnitude;
                if (nearOne <= nearTwo && nearOne <= nearThree) (best, c) = (one, d);
                else if (nearTwo <= nearThree) (best, b) = (two, d);
                else (best, a) = (three, d);
            }

            return best;
        }

        // Whether a point is on the same side of a triangle as another. Never for a triangle or a point that spans nothing.
        static bool Between(Vector3 p, Vector3 one, Vector3 two, Vector3 three, Vector3 other)
        {
            Vector3 normal = Vector3.Cross(two - one, three - one);
            return Vector3.Dot(normal, p - one) * Vector3.Dot(normal, other - one) > 0f;
        }
    }
}
