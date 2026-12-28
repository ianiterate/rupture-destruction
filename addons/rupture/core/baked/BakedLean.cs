// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>On a heavy falling part, where there are more buildings than its own: tells the one it leans on how hard. Added by the part itself.</summary>
    [AddComponentMenu("")]
    public class BakedLean : MonoBehaviour
    {
        internal BakedBody body;

        void OnCollisionStay(Collision c)
        {
            // (Its part went back to the pool, and this goes at the end of the frame: the part may fall again before that, with another.)
            if (!body || !body.active || body.frozen || c.rigidbody) return;
            var onto = c.collider.GetComponentInParent<BakedBuilding>();
            if (onto && onto != body.building && BuildingPushes.Weighs(body, onto)) onto.pushes.PushedBy(body, c);
        }
    }
}
