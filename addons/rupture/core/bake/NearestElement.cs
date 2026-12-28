// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Finds the part of a building that something sits on when nothing says which.</summary>
    static class NearestElement
    {
        /// <summary>The number of the part whose own box is nearest to a point of the building.</summary>
        internal static int To(Vector3 point, List<BakeElement> elements)
        {
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < elements.Count; i++)
            {
                var e = elements[i];
                Vector3 local = e.toStructure.inverse.MultiplyPoint3x4(point);
                float d = e.toStructure.MultiplyVector(e.mesh.bounds.ClosestPoint(local) - local).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }
}
