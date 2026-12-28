// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Two elements held together across a contact, or an element standing on the ground (b = -1). In the building's space.</summary>
    public struct BakeJoint
    {
        /// <summary>The two elements (indices into the elements list); b = -1 for the ground.</summary>
        public int a, b;
        /// <summary>Centre of the contact and its half-size along its two directions (one component is zero).</summary>
        public Vector3 point, extent;
        /// <summary>m2</summary>
        public float area;
    }
}
