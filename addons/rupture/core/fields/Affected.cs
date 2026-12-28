// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Tells what a tool (a blast, an activator, a field) is set to touch from what it leaves alone.</summary>
    static class Affected
    {
        /// <summary>Whether something is on the layers and has the tag that were chosen.</summary>
        /// <param name="one">What it is asked of.</param>
        /// <param name="layers">Only things on these layers.</param>
        /// <param name="tag">Only things with this tag. Empty: any.</param>
        internal static bool By(GameObject one, LayerMask layers, string tag = null) =>
            (layers.value & (1 << one.layer)) != 0 && (string.IsNullOrEmpty(tag) || one.CompareTag(tag));
    }
}
