// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>A blow that found the pieces not ready is kept until they are.</summary>
    sealed class WaitingBlow
    {
        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly ObjectCutting cutting;

        // A blow that found the pieces not ready, kept until they are.
        bool waits;
        Vector3 waitingPoint, waitingVelocity;
        float waitingEnergy;

        /// <summary>Initializes a new instance of the <see cref="WaitingBlow"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal WaitingBlow(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            cutting = target.Cutting;
        }

        /// <summary>
        /// Break now if the pieces are ready; otherwise start the cut round the point struck, if none is under way, and break when
        /// it is done (see BreakIfReady). The first blow is the one remembered.
        /// </summary>
        internal void BreakSoon(Vector3 point, Vector3 velocity, float energy)
        {
            if (target.IsBroken || !solid.Source) return;
            if (cutting.Ready && RuptureManager.CanBreakNow) { target.Break(point, velocity, energy); return; }
            if (waits || !(cutting.Ready || cutting.StartAround(point))) return;
            waits = true;
            cutting.Hurry();
            waitingPoint = point; waitingVelocity = velocity; waitingEnergy = energy;
        }

        /// <summary>The blow that waited, once the pieces are ready for it.</summary>
        internal void BreakIfReady()
        {
            if (!waits || !cutting.Ready || !RuptureManager.CanBreakNow) return;
            waits = false;
            target.Break(waitingPoint, waitingVelocity, waitingEnergy);
        }

        /// <summary>None waits any more.</summary>
        internal void Forget() => waits = false;
    }
}
