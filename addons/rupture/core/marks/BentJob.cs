// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>Bends every point of a mesh along with a <see cref="BentCurve"/> and the dents in it, and finds the way its surface faces there.</summary>
    [BurstCompile]
    struct BentJob : IJob
    {
        const float Step = 0.004f;          // m: so far to both sides of a point the surface is looked at

        /// <summary>How it bows.</summary>
        public BentCurve curve;

        /// <summary>The dents in it.</summary>
        [ReadOnly] public NativeArray<BentDent> dents;

        /// <summary>The points and the way they faced before it was bent, at real size.</summary>
        [ReadOnly] public NativeArray<Vector3> straight, faced;

        /// <summary>How large the mesh is drawn.</summary>
        public Vector3 scale;

        /// <summary>The same now, in the space of the mesh, and the lowest and highest corner of the box round it.</summary>
        [WriteOnly] public NativeArray<Vector3> points, normals, box;

        /// <inheritdoc />
        public void Execute()
        {
            Vector3 back = new(1f / scale.x, 1f / scale.y, 1f / scale.z), low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            for (int i = 0; i < straight.Length; i++)
            {
                Vector3 at = Moved(straight[i]), point = Vector3.Scale(at, back), way = faced[i];
                if (curve.bows || at != straight[i])
                {
                    var (along, up) = Geometry.Sideways(way);
                    way = Facing(at, Moved(straight[i] + (along * Step)), Moved(straight[i] + (up * Step)), way);
                }

                points[i] = point;
                normals[i] = Vector3.Scale(way, scale).normalized;
                low = Vector3.Min(low, point);
                high = Vector3.Max(high, point);
            }

            box[0] = low;
            box[1] = high;
        }

        Vector3 Moved(Vector3 at)
        {
            Vector3 to = curve.Moved(at);
            for (int i = 0; i < dents.Length; i++) to += dents[i].Moves(at);
            return to;
        }

        /// <summary>The way a surface faces at a point that has moved.</summary>
        /// <param name="shape">What it goes along with.</param>
        /// <param name="at">The point, before.</param>
        /// <param name="moved">Where it has moved to.</param>
        /// <param name="normal">The way it faced, of length 1.</param>
        internal static Vector3 Faced(BentShape shape, Vector3 at, Vector3 moved, Vector3 normal)
        {
            var (along, up) = Geometry.Sideways(normal);
            return Facing(moved, shape.Moved(at + (along * Step)), shape.Moved(at + (up * Step)), normal);
        }

        static Vector3 Facing(Vector3 moved, Vector3 beside, Vector3 above, Vector3 otherwise)
        {
            Vector3 faces = Vector3.Cross(beside - moved, above - moved);
            // (Not Vector3.normalized: that gives nothing for one this short.)
            float length = faces.magnitude;
            return length > 1e-9f ? faces / length : otherwise;
        }
    }
}
