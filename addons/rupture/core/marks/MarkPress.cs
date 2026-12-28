// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>One corner of the surface that a mark covers.</summary>
    struct MarkCorner
    {
        /// <summary>Where it lies, and the way the surface faces there.</summary>
        public Vector3 at, normal;

        /// <summary>The way the picture runs from left to right; w says to which side of it up is.</summary>
        public Vector4 across;

        /// <summary>The place in the sheet of marks.</summary>
        public Vector2 uv;
    }

    /// <summary>Presses a mark onto triangles: what lies in its box is cut out of them, so a mark never hangs over an edge or in a hole.</summary>
    sealed class MarkPress
    {
        const float Facing = 0.25f;     // a side that looks further away than this from the mark's own way bears none of it

        readonly Vector3[] corners = new Vector3[16], cut = new Vector3[16];
        readonly List<MarkCorner> made = new();
        Matrix4x4 box, toBox;
        Vector3 outward, up, across;
        Rect cell;

        /// <summary>Whether anything lies in it so far.</summary>
        internal bool Empty => made.Count == 0;

        /// <summary>Takes up a stamp.</summary>
        /// <param name="stamp">Where it goes, in the space the triangles will be told in.</param>
        /// <param name="picture">Its place in the sheet of marks.</param>
        internal void Begin(MarkStamp stamp, Rect picture)
        {
            made.Clear();
            box = stamp.box;
            toBox = box.inverse;
            outward = stamp.Outward;
            across = ((Vector3)box.GetColumn(0)).normalized;
            up = ((Vector3)box.GetColumn(1)).normalized;
            cell = picture;
        }

        /// <summary>Presses it onto part of a mesh.</summary>
        /// <param name="points">The mesh's points.</param>
        /// <param name="triangles">The corners of the triangles, three by three.</param>
        /// <param name="to">From the mesh's space to that of the stamp.</param>
        internal void Onto(Vector3[] points, int[] triangles, Matrix4x4 to)
        {
            Matrix4x4 inBox = toBox * to;
            bool mirrored = to.determinant < 0f;
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Vector3 a = inBox.MultiplyPoint3x4(points[triangles[t]]), b = inBox.MultiplyPoint3x4(points[triangles[t + 1]]), c = inBox.MultiplyPoint3x4(points[triangles[t + 2]]);
                if (Outside(a, b, c)) continue;
                if (mirrored) (b, c) = (c, b);
                Press(a, b, c);
            }
        }

        /// <summary>What it covers, as separate triangles.</summary>
        /// <returns>Three corners for each.</returns>
        internal MarkCorner[] Take()
        {
            var all = made.ToArray();
            made.Clear();
            return all;
        }

        static bool Outside(Vector3 a, Vector3 b, Vector3 c)
        {
            for (int i = 0; i < 3; i++)
                if ((a[i] > 1f && b[i] > 1f && c[i] > 1f) || (a[i] < -1f && b[i] < -1f && c[i] < -1f)) return true;
            return false;
        }

        // One triangle, in the box.
        void Press(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 way = Vector3.Cross(box.MultiplyVector(b - a), box.MultiplyVector(c - a));
            float twice = way.magnitude;
            if (twice < 1e-12f) return;
            way /= twice;
            if (Vector3.Dot(way, outward) < Facing) return;
            corners[0] = a; corners[1] = b; corners[2] = c;
            int n = 3;
            for (int side = 0; side < 6 && n > 2; side++) n = Cut(n, side >> 1, (side & 1) == 0 ? 1f : -1f);
            if (n < 3) return;
            Vector3 along = (across - way * Vector3.Dot(across, way)).normalized;
            float hand = Vector3.Dot(Vector3.Cross(way, along), up) < 0f ? -1f : 1f;
            var tangent = new Vector4(along.x, along.y, along.z, hand);
            for (int i = 2; i < n; i++) { Add(0, way, tangent); Add(i - 1, way, tangent); Add(i, way, tangent); }
        }

        void Add(int i, Vector3 way, Vector4 along)
        {
            Vector3 p = corners[i];
            made.Add(new MarkCorner
            {
                at = box.MultiplyPoint3x4(p), normal = way, across = along,
                uv = new Vector2(cell.x + (p.x * 0.5f + 0.5f) * cell.width, cell.y + (p.y * 0.5f + 0.5f) * cell.height),
            });
        }

        // Cuts off what lies beyond one side of the box. Returns how many corners are left.
        int Cut(int n, int axis, float sign)
        {
            int left = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = corners[i], q = corners[(i + 1) % n];
                float dp = 1f - sign * p[axis], dq = 1f - sign * q[axis];
                if (dp >= 0f) cut[left++] = p;
                if ((dp < 0f) != (dq < 0f)) cut[left++] = Vector3.Lerp(p, q, dp / (dp - dq));
            }

            System.Array.Copy(cut, corners, left);
            return left;
        }
    }
}
