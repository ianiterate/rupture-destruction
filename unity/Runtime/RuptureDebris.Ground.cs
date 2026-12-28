using UnityEngine;

namespace Rupture
{
    public partial class RuptureDebris
    {
        static RaycastHit[] hits = new RaycastHit[32];

        // The ground under a point: the highest thing below it that will still be there later, so nothing that
        // moves and nothing that can break (a piece left lying on a wall that then falls would hang in the air).
        float GroundUnder(Vector3 p)
        {
            int n = RuptureWorld.Physics.AllAlong(p + Vector3.up * 0.5f, Vector3.down, 300f, ref hits, ground);
            float best = p.y - 60f;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c.attachedRigidbody || hits[i].point.y <= best) continue;
                if (c.GetComponentInParent<IRuptureTarget>() != null) continue;
                best = hits[i].point.y;
            }
            return best;
        }
    }
}
