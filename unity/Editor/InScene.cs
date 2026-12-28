using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>The switched-on objects of one kind in the open scenes, for Inspectors: these draw many times a second, and look for them only after a change.</summary>
    /// <typeparam name="T">The kind.</typeparam>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "S2743", Justification = "One list for each kind is what it is for.")]
    static class InScene<T>
        where T : Object
    {
        static T[] all;
        static int lookedAt;

        /// <summary>All of them. (One that was destroyed since the last change is still among them, as null.)</summary>
        internal static T[] All
        {
            get
            {
                if (all != null && lookedAt == SceneChanges.Count) return all;
                lookedAt = SceneChanges.Count;
                return all = Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
            }
        }
    }
}
