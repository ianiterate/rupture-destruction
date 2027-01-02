// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Which pieces of an object are fixed: those inside a Rupture Foundation box, or with none, those at its base.</summary>
    sealed class ObjectFooting
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSolid solid;

        // How low each piece reaches in the object as it is turned. (To look through all the corners takes time, and can be done before a blow.)
        float[] lows;
        List<Mesh> lowsOf;
        Vector3 lowsFor;

        /// <summary>Initializes a new instance of the <see cref="ObjectFooting"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectFooting(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            solid = target.Solid;
        }

        /// <summary>Which pieces are fixed: those inside a Rupture Foundation box, or with none, those at the object's base.</summary>
        internal bool[] Anchors(int n, System.Func<int, Vector3[]> vertices, System.Func<int, Vector3> centre)
        {
            var t = transform;
            var result = new bool[n];
            bool boxed = false;
            foreach (var box in Foundations())
            {
                if (!box || !box.isActiveAndEnabled) continue;
                for (int i = 0; i < n; i++)
                {
                    result[i] |= box.Contains(t.position + t.rotation * centre(i));
                    boxed |= result[i];
                }
            }

            if (boxed) return result;
            // The base: the lowest the object reaches, in the world.
            float floor = float.MaxValue, high = t.position.y;
            Vector3 up = Quaternion.Inverse(t.rotation) * Vector3.up;
            var lowest = new float[n];
            for (int i = 0; i < n; i++)
            {
                lowest[i] = high + LowOf(i, n, up, vertices);
                floor = Mathf.Min(floor, lowest[i]);
            }

            var mesh = solid.Source ? solid.Source : ShownMesh.Of(target.gameObject);
            float rest = Mathf.Max(0.02f, mesh ? Geometry.Scaled(mesh.bounds, t.lossyScale).size.y * 0.02f : 0.02f);
            for (int i = 0; i < n; i++) result[i] = lowest[i] <= floor + rest;
            return result;
        }

        /// <summary>Looks how low a piece reaches, before that has to be known.</summary>
        internal void LookAt(int i)
        {
            var cutting = target.Cutting;
            LowOf(i, cutting.arrays.Count, Quaternion.Inverse(transform.rotation) * Vector3.up, cutting.VerticesOf);
        }

        float LowOf(int i, int n, Vector3 up, System.Func<int, Vector3[]> vertices)
        {
            var cut = target.Cutting.meshes;
            if (lows == null || lows.Length != n || !ReferenceEquals(lowsOf, cut) || !lowsFor.Equals(up))
            {
                if (lows == null || lows.Length != n) lows = new float[n];
                System.Array.Fill(lows, float.NaN);
                lowsOf = cut;
                lowsFor = up;
            }

            if (!float.IsNaN(lows[i])) return lows[i];
            float low = float.MaxValue;
            foreach (var v in vertices(i)) low = Mathf.Min(low, (up.x * v.x) + (up.y * v.y) + (up.z * v.z));
            return lows[i] = low;
        }

        /// <summary>Whether a part it was cut into stays where it is: it reaches into a Rupture Foundation box.</summary>
        /// <param name="part">The part, in the object's space at its real size.</param>
        /// <param name="along">The plane it was cut along, in that space; null when a shape cut it.</param>
        internal bool Holds(SlicedPart part, Plane? along)
        {
            var t = transform;
            foreach (var box in Foundations())
            {
                if (!box || !box.isActiveAndEnabled) continue;
                if (along is { } cut && !box.Reaches(p => cut.GetDistanceToPoint(Quaternion.Inverse(t.rotation) * (p - t.position)) * (part.side == 0 ? 1f : -1f))) continue;
                if (part.hulls.Count < 2) { if (box.Meets(part.hull, t.position, t.rotation)) return true; }
                else foreach (var hull in part.hulls) if (box.Meets(hull, t.position, t.rotation)) return true;
            }

            return false;
        }

        // In play the enabled boxes are listed; in the Editor they are looked up.
        static IReadOnlyList<RuptureFoundation> Foundations() =>
            Application.isPlaying ? RuptureFoundation.All : Object.FindObjectsByType<RuptureFoundation>(FindObjectsInactive.Exclude);
    }
}
