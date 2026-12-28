using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A grenade in flight: what happens on the first thing it touches, happens once.</summary>
    public sealed class Grenade : MonoBehaviour
    {
        const float Before = 0.1f;      // m off what it touched

        /// <summary>What happens there.</summary>
        internal Action<Vector3> Met { get; set; }

        // (Unity also reports what a fast body only flies past: that has no contact.)
        void OnCollisionEnter(Collision met)
        {
            if (Met == null || met.contactCount == 0) return;
            var touch = met.GetContact(0);
            Met(touch.point + touch.normal * Before);
            Met = null;
            Destroy(gameObject);
        }
    }
}
