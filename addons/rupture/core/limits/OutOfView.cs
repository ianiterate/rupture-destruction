// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>What a camera can see, and how far outside that something is.</summary>
    sealed class OutOfView
    {
        readonly Plane[] planes = new Plane[6];

        /// <summary>From now on, what this camera sees from where it is.</summary>
        internal void Look(Camera camera) => GeometryUtility.CalculateFrustumPlanes(camera, planes);

        /// <summary>How far a ball lies outside the view, m: never more than it really is. 0 or less: some of it may be seen.</summary>
        internal float Outside(Vector3 centre, float radius)
        {
            float most = float.MinValue;
            foreach (var plane in planes) most = Mathf.Max(most, -plane.GetDistanceToPoint(centre) - radius);
            return most;
        }

        /// <summary>The same for a box along the axes.</summary>
        internal float Outside(Bounds box)
        {
            float most = float.MinValue;
            foreach (var plane in planes)
            {
                Vector3 n = plane.normal, e = box.extents;
                float reach = Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z;
                most = Mathf.Max(most, -plane.GetDistanceToPoint(box.center) - reach);
            }
            return most;
        }

        /// <summary>Draws the view grown by a distance on all sides, as gizmo lines.</summary>
        internal void Draw(float grownBy)
        {
            // (Unity hands them over as left, right, bottom, top, near, far.)
            var corner = new Vector3[8];
            for (int i = 0; i < 8; i++) corner[i] = Meet(planes[i & 1], planes[2 + (i >> 1 & 1)], planes[4 + (i >> 2 & 1)], grownBy);
            for (int i = 0; i < 8; i++)
                for (int way = 1; way < 8; way <<= 1)
                    if ((i & way) == 0) Gizmos.DrawLine(corner[i], corner[i | way]);
        }

        static Vector3 Meet(Plane a, Plane b, Plane c, float grownBy)
        {
            Vector3 bc = Vector3.Cross(b.normal, c.normal), ca = Vector3.Cross(c.normal, a.normal), ab = Vector3.Cross(a.normal, b.normal);
            return -((a.distance + grownBy) * bc + (b.distance + grownBy) * ca + (c.distance + grownBy) * ab) / Vector3.Dot(a.normal, bc);
        }
    }
}
