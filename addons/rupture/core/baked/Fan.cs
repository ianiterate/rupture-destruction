// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>The flat fan a beam sweeps from one direction to another, and which boxes it passes through.</summary>
    readonly struct Fan
    {
        readonly Vector3 from, along, side, normal;   // along: the middle of the sweep
        readonly float half, reach, thick;            // half the angle swept, radians; how far; half the thickness

        Fan(Vector3 from, Vector3 along, Vector3 side, Vector3 normal, float half, float reach, float thick)
        { this.from = from; this.along = along; this.side = side; this.normal = normal; this.half = half; this.reach = reach; this.thick = thick; }

        public Fan(Vector3 from, Vector3 a, Vector3 b, float reach, float thick)
        {
            this.from = from; this.reach = reach; this.thick = thick;
            along = (a + b).normalized;
            if (along == Vector3.zero) along = a;
            normal = Vector3.Cross(a, b);
            half = 0.5f * Mathf.Atan2(normal.magnitude, Vector3.Dot(a, b));
            // Held still, or all but, there is no plane yet: any that the beam lies in will do. (Unity's Normalize
            // makes a vector shorter than 1e-5 zero, and a fan without a plane would pass through everything.)
            if (normal.sqrMagnitude < 1e-8f) normal = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
            normal.Normalize();
            side = Vector3.Cross(normal, along);
        }

        /// <summary>The same fan in a transform's space (which may be scaled evenly).</summary>
        public Fan In(Transform t)
        {
            float scale = 1f / Mathf.Max(1e-5f, Mathf.Abs(t.lossyScale.x));
            return new Fan(t.InverseTransformPoint(from), t.InverseTransformDirection(along),
                t.InverseTransformDirection(side), t.InverseTransformDirection(normal), half, reach * scale, thick * scale);
        }

        public bool Touches(Bounds b) => Touches(b.center, new Vector3(b.extents.x, 0, 0), new Vector3(0, b.extents.y, 0), new Vector3(0, 0, b.extents.z));

        public bool Touches(Bounds b, Matrix4x4 to) => Touches(to.MultiplyPoint3x4(b.center),
            to.MultiplyVector(new Vector3(b.extents.x, 0, 0)), to.MultiplyVector(new Vector3(0, b.extents.y, 0)), to.MultiplyVector(new Vector3(0, 0, b.extents.z)));

        // A box by its middle and its three half edges.
        bool Touches(Vector3 centre, Vector3 x, Vector3 y, Vector3 z)
        {
            Vector3 d = centre - from;
            if (Mathf.Abs(Vector3.Dot(d, normal)) > thick + Span(normal, x, y, z)) return false;
            float ahead = Vector3.Dot(d, along), deep = Span(along, x, y, z);
            if (ahead + deep < 0f || ahead - deep > reach) return false;
            // Outside either edge of the sweep?
            float sin = Mathf.Sin(half), cos = Mathf.Cos(half);
            Vector3 right = side * cos - along * sin, left = -side * cos - along * sin;
            return Vector3.Dot(d, right) <= thick + Span(right, x, y, z) && Vector3.Dot(d, left) <= thick + Span(left, x, y, z);
        }

        static float Span(Vector3 on, Vector3 x, Vector3 y, Vector3 z) =>
            Mathf.Abs(Vector3.Dot(on, x)) + Mathf.Abs(Vector3.Dot(on, y)) + Mathf.Abs(Vector3.Dot(on, z));
    }
}
