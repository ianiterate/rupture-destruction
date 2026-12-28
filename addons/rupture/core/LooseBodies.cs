// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture
{
    /// <summary>The loose bodies in a box that something which moves the air takes along.</summary>
    sealed class LooseBodies
    {
        static Collider[] hits = new Collider[256];

        readonly HashSet<Rigidbody> found = new();
        readonly List<Rigidbody> bodies = new();

        /// <summary>The parts of buildings that lie there at rest, as they were found the last time.</summary>
        internal readonly List<BakedBody> settled = new();

        /// <summary>Looks for them.</summary>
        /// <param name="centre">The box's middle, world space.</param>
        /// <param name="half">Half its size.</param>
        /// <param name="turn">How it is turned.</param>
        /// <param name="layers">Only bodies on these layers.</param>
        /// <param name="heaviest">Only bodies up to this mass, kg. 0: any.</param>
        /// <returns>Each of them once, until the next time this is asked.</returns>
        internal List<Rigidbody> In(Vector3 centre, Vector3 half, Quaternion turn, LayerMask layers, float heaviest)
        {
            int count = RuptureWorld.Physics.AllInBox(centre, Geometry.Abs(half), turn, ref hits, layers);
            found.Clear();
            bodies.Clear();
            settled.Clear();
            for (int i = 0; i < count; i++)
            {
                var body = hits[i].attachedRigidbody;
                if (!body || (heaviest > 0f && body.mass > heaviest) || !found.Add(body)) continue;
                if (!body.isKinematic) bodies.Add(body);
                else if (body.TryGetComponent<BakedBody>(out var part) && part.frozen && !part.left.held) settled.Add(part);
            }

            return bodies;
        }
    }
}
