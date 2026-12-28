// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // What it touches in the world: what carries it, and the floor it can run down to.
    internal sealed partial class SoftLattice
    {
        /// <summary>Finds what lies under every point that can move: it falls no farther than that.</summary>
        internal void FindFloors(PhysicsScene physics, Matrix4x4 toWorld, Transform own)
        {
            if (!Loose) return;
            var back = toWorld.inverse;
            float lift = Mathf.Min(0.15f, Mathf.Min(Cell.x, Cell.y, Cell.z) * 0.5f), reach = lift + 0.5f;
            for (int i = 0; i < Count; i++)
            {
                if (((i + steps) & 3) != 0 && steps > 0) continue;
                Vector3 p = toWorld.MultiplyPoint3x4(at[i]);
                int n = physics.AllAlong(p + Vector3.up * lift, Vector3.down, reach, ref hits);
                float nearest = float.MaxValue;
                floors[i] = 0;
                for (int k = 0; k < n; k++)
                {
                    var hit = hits[k];
                    if (hit.distance >= nearest || hit.collider.transform.IsChildOf(own) || Moves(hit.collider)) continue;
                    nearest = hit.distance;
                    floors[i] = 1;
                    floorAt[i] = back.MultiplyPoint3x4(hit.point + hit.normal * 0.003f);
                    floorUp[i] = back.MultiplyVector(hit.normal).normalized;
                }
            }
        }

        /// <summary>Holds the points that touch something that stands still.</summary>
        internal void HoldWhatTouches(PhysicsScene physics, Matrix4x4 toWorld, Transform own)
        {
            float lowest = float.MaxValue;
            for (int i = 0; i < Count; i++) lowest = Mathf.Min(lowest, toWorld.MultiplyPoint3x4(at[i]).y);
            int bottom = 0, carried = 0;
            bool hangs = false;
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = toWorld.MultiplyPoint3x4(at[i]);
                held[i] = HowHeld(physics, p, own, ref hangs);
                if (p.y > lowest + Mathf.Min(Cell.x, Cell.y, Cell.z) * 0.5f) continue;
                bottom++;
                if (held[i] != 0) carried++;
            }
            // (A column does, or what lies flat; a beam over a gap does not, nor what is built into a wall.)
            standsAlone = !hangs && (carried == 0 || carried * 5 >= bottom * 2);
        }

        // What the things that stand still do to a point: SoftJob.Stands, SoftJob.Hangs or 0, nothing.
        static byte HowHeld(PhysicsScene physics, Vector3 p, Transform own, ref bool hangs)
        {
            byte how = 0;
            int n = physics.AllInBall(p, 0.03f, ref near);
            for (int k = 0; k < n; k++)
            {
                if (near[k].transform.IsChildOf(own) || Moves(near[k])) continue;
                // (What lies under it only carries it.)
                bool under = near[k].Raycast(new Ray(p + Vector3.up * 0.1f, Vector3.down), out _, 0.2f);
                how = (byte)Mathf.Max(how, under ? SoftJob.Stands : SoftJob.Hangs);
                hangs |= !under;
            }
            return how;
        }

        /// <summary>Holds the points at one end of its box, or at both.</summary>
        /// <param name="axis">0, 1 or 2: x, y or z.</param>
        /// <param name="lowEnd">The low end.</param>
        /// <param name="highEnd">The high end.</param>
        /// <param name="stands">Whether it stands on that end, and does not hang from it.</param>
        internal void HoldEnds(int axis, bool lowEnd, bool highEnd, bool stands = false)
        {
            float from = low[axis] + Cell[axis] * 0.5f, to = low[axis] + Cell[axis] * (size[axis] - 0.5f);
            standsAlone = stands;
            byte how = stands ? SoftJob.Stands : SoftJob.Hangs;
            for (int i = 0; i < Count; i++) held[i] = (lowEnd && start[i][axis] < from) || (highEnd && start[i][axis] > to) ? how : (byte)0;
        }

        static bool Moves(Collider c) => c.attachedRigidbody && !c.attachedRigidbody.isKinematic;
    }
}
