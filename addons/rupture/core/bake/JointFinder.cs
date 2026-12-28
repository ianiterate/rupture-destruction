// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Finds what holds a building together: which of its pieces touch, and which stand on the ground.</summary>
    static class JointFinder
    {
        /// <summary>The joints of a building.</summary>
        /// <param name="boxes">The box round each of its pieces, in the building's space.</param>
        /// <param name="foundation">For each piece whether it is a foundation, wherever it stands.</param>
        /// <param name="gap">How far apart two pieces may be and still touch, m.</param>
        /// <param name="groundHeight">How far above the lowest point a piece may begin and still stand on the ground, m.</param>
        /// <returns>Where they meet, and how much of them does.</returns>
        internal static List<BakeJoint> Find(List<Bounds> boxes, List<bool> foundation, float gap, float groundHeight)
        {
            var joints = new List<BakeJoint>();
            if (boxes.Count == 0) return joints;
            Touching(boxes, gap, joints);
            Standing(boxes, foundation, groundHeight, joints);
            ThroughSlabs(boxes, joints);
            return joints;
        }

        // Pieces that touch: their boxes, grown by the gap, overlap in a thin slab with real area.
        static void Touching(List<Bounds> boxes, float gap, List<BakeJoint> joints)
        {
            var order = new List<int>();
            for (int i = 0; i < boxes.Count; i++) order.Add(i);
            order.Sort((a, b) => boxes[a].min.x.CompareTo(boxes[b].min.x));
            for (int oi = 0; oi < order.Count; oi++)
            {
                int a = order[oi];
                var ba = boxes[a]; ba.Expand(gap * 2f);
                for (int oj = oi + 1; oj < order.Count; oj++)
                {
                    int b = order[oj];
                    if (boxes[b].min.x > ba.max.x) break;
                    var bb = boxes[b]; bb.Expand(gap * 2f);
                    if (Contact(ba, bb, gap, out var joint)) { joint.a = a; joint.b = b; joints.Add(joint); }
                }
            }
        }

        // Pieces at the building's lowest point stand on the ground, and so do its foundations.
        static void Standing(List<Bounds> boxes, List<bool> foundation, float groundHeight, List<BakeJoint> joints)
        {
            float lowest = float.MaxValue;
            foreach (var b in boxes) lowest = Mathf.Min(lowest, b.min.y);
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = boxes[i];
                if (b.min.y > lowest + groundHeight && !foundation[i]) continue;
                joints.Add(new BakeJoint
                {
                    a = i, b = -1,
                    point = new Vector3(b.center.x, b.min.y, b.center.z),
                    extent = new Vector3(b.extents.x, 0f, b.extents.z),
                    area = b.size.x * b.size.z,
                });
            }
        }

        // A slab lying on the ground carries what stands on it straight down into the ground: a wall on a
        // ground slab is on the ground too where they meet, so a blow that breaks the slab beside it does
        // not leave the wall hanging from its neighbours.
        static void ThroughSlabs(List<Bounds> boxes, List<BakeJoint> joints)
        {
            var grounded = new bool[boxes.Count];
            foreach (var j in joints) if (j.b < 0) grounded[j.a] = true;
            int count = joints.Count;
            for (int k = 0; k < count; k++)
            {
                var j = joints[k];
                if (j.b < 0 || j.extent.y != 0f || grounded[j.a] == grounded[j.b]) continue;
                int upper = grounded[j.a] ? j.b : j.a, lower = grounded[j.a] ? j.a : j.b;
                if (boxes[upper].center.y <= boxes[lower].center.y) continue;
                // (Only a slab: flat, lying down. A roof resting on walls that stand on the ground is held up by
                // those walls, and must come down when they go.)
                Vector3 slab = boxes[lower].size;
                if (slab.y > 0.5f * Mathf.Min(slab.x, slab.z)) continue;
                joints.Add(new BakeJoint { a = upper, b = -1, point = j.point, extent = j.extent, area = j.area });
            }
        }

        // The contact of two grown boxes: thin along one axis, with real area across the other two.
        static bool Contact(Bounds a, Bounds b, float gap, out BakeJoint joint)
        {
            joint = default;
            Vector3 lo = Vector3.Max(a.min, b.min), hi = Vector3.Min(a.max, b.max), size = hi - lo;
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f) return false;
            int axis = Geometry.Thinnest(size);
            // Only an edge or a corner in common: no joint. (Each box was grown by the gap on every side, so
            // boxes that meet edge to edge still overlap by twice the gap across.)
            float minCross = gap * 2f + 5e-3f;
            for (int k = 0; k < 3; k++) if (k != axis && size[k] <= minCross) return false;
            var extent = size * 0.5f; extent[axis] = 0f;
            float area = 1f; for (int k = 0; k < 3; k++) if (k != axis) area *= size[k];
            joint = new BakeJoint { point = (lo + hi) * 0.5f, extent = extent, area = area };
            return true;
        }
    }
}
