// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Questions to the physics that get every answer. Unity fills the list it is given and leaves out the rest, in no
    /// order, so with too short a list the nearest thing may be the one that is missing. Here a list that comes back full is made
    /// longer and the question asked again: it costs that once, for the longer list is kept.
    /// </summary>
    static class PhysicsQueries
    {
        const QueryTriggerInteraction NoTriggers = QueryTriggerInteraction.Ignore;

        /// <summary>Everything a ray meets, in no order.</summary>
        /// <param name="physics">The physics scene to ask.</param>
        /// <param name="from">Where the ray starts.</param>
        /// <param name="way">Where it goes, of length 1.</param>
        /// <param name="reach">How far, m.</param>
        /// <param name="hits">The list that is filled; replaced by a longer one when it is too short.</param>
        /// <param name="layers">The layers it can meet.</param>
        /// <returns>How many of the list are filled.</returns>
        internal static int AllAlong(this PhysicsScene physics, Vector3 from, Vector3 way, float reach, ref RaycastHit[] hits, int layers = ~0)
        {
            int n;
            while ((n = physics.Raycast(from, way, hits, reach, layers, NoTriggers)) == hits.Length) hits = new RaycastHit[n * 2];
            return n;
        }

        /// <summary>Everything that touches a box, in no order.</summary>
        /// <param name="physics">The physics scene to ask.</param>
        /// <param name="middle">The middle of the box.</param>
        /// <param name="half">Half its size.</param>
        /// <param name="turned">How it is turned.</param>
        /// <param name="found">The list that is filled; replaced by a longer one when it is too short.</param>
        /// <param name="layers">The layers that count.</param>
        /// <returns>How many of the list are filled.</returns>
        internal static int AllInBox(this PhysicsScene physics, Vector3 middle, Vector3 half, Quaternion turned, ref Collider[] found, int layers = ~0)
        {
            int n;
            while ((n = physics.OverlapBox(middle, half, found, turned, layers, NoTriggers)) == found.Length) found = new Collider[n * 2];
            return n;
        }

        /// <summary>Everything that touches a ball, in no order.</summary>
        /// <param name="physics">The physics scene to ask.</param>
        /// <param name="middle">The middle of the ball.</param>
        /// <param name="radius">Its radius, m.</param>
        /// <param name="found">The list that is filled; replaced by a longer one when it is too short.</param>
        /// <returns>How many of the list are filled.</returns>
        internal static int AllInBall(this PhysicsScene physics, Vector3 middle, float radius, ref Collider[] found)
        {
            int n;
            while ((n = physics.OverlapSphere(middle, radius, found, ~0, NoTriggers)) == found.Length) found = new Collider[n * 2];
            return n;
        }
    }
}
