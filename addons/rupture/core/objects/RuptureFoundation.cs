// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A box that marks what is fixed. Pieces of a <see cref="BreakableObject"/> that holds together whose
    /// middle lies inside it stay put while the rest can fall (without one, the pieces at the object's base
    /// are the fixed ones): a sign fixed at its top, a beam built into a wall. It does so for every such object in the scene that it reaches
    /// into, wherever the box hangs in the hierarchy, and an object with even one piece in it no longer stands on its base. Elements of a
    /// <see cref="BreakableBuilding"/> whose middle lies inside it are baked as foundation. Move, turn and
    /// scale it like any object; it is drawn in the Scene view. Sliced or cut with a shape, the parts of an object that
    /// reach into it stay put as well.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Foundation")]
    [HelpURL(Manual.Components + "RuptureFoundation.md")]
    public class RuptureFoundation : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "What lies inside this box is held up for good, of every breakable object it reaches into, also one it was not meant for. An object with a piece in it no longer stands on its base. Bake a Breakable Building again after moving it.";

        /// <summary>The box's middle, in this object's own space.</summary>
        [Tooltip("The box's middle, in this object's own space.")]
        public Vector3 centre;
        /// <summary>The box's size, in this object's own space.</summary>
        [Tooltip("The box's size, in this object's own space.")]
        public Vector3 size = Vector3.one;

        static readonly List<RuptureFoundation> all = new();

        /// <summary>Every enabled foundation box in the scene.</summary>
        public static IReadOnlyList<RuptureFoundation> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>Whether a point lies inside this box.</summary>
        /// <param name="point">The point, world space.</param>
        public bool Contains(Vector3 point)
        {
            Vector3 p = transform.InverseTransformPoint(point) - centre;
            return Mathf.Abs(p.x) <= size.x * 0.5f && Mathf.Abs(p.y) <= size.y * 0.5f && Mathf.Abs(p.z) <= size.z * 0.5f;
        }

        /// <summary>Whether a point lies inside any enabled foundation box.</summary>
        /// <param name="point">The point, world space.</param>
        public static bool Holds(Vector3 point)
        {
            foreach (var f in all) if (f && f.Contains(point)) return true;
            return false;
        }

        /// <summary>Whether something with these corners reaches into it, as far as its own three directions tell.</summary>
        /// <param name="corners">They, seen from a place.</param>
        /// <param name="at">That place, world space.</param>
        /// <param name="turn">How it is turned.</param>
        internal bool Meets(IReadOnlyList<Vector3> corners, Vector3 at, Quaternion turn)
        {
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            foreach (var corner in corners)
            {
                Vector3 p = transform.InverseTransformPoint(at + turn * corner) - centre;
                low = Vector3.Min(low, p);
                high = Vector3.Max(high, p);
            }

            Vector3 half = size * 0.5f;
            return low.x < half.x && low.y < half.y && low.z < half.z && high.x > -half.x && high.y > -half.y && high.z > -half.z;
        }

        /// <summary>Whether any corner of it lies on the right side of something.</summary>
        /// <param name="side">Above 0 for a point on that side, world space.</param>
        internal bool Reaches(System.Func<Vector3, float> side)
        {
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
                if (side(transform.TransformPoint(centre + Vector3.Scale(size, corner))) > 0f) return true;
            }

            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(centre, size);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.15f, 0.18f);
            Gizmos.DrawCube(centre, size);
        }
    }
}
