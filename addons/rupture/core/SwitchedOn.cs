// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // What counts as part of an object that may itself be switched off while its cut is saved or it is baked: all
    // that is switched on below it. Unity's own searches leave out everything under a parent that is off.
    static class SwitchedOn
    {
        /// <summary>Whether an object and all its parents up to the root are switched on. The root itself and what it is in do not count.</summary>
        public static bool Below(Transform root, Transform t)
        {
            for (; t && t != root; t = t.parent) if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>Whether an object is there when another is: switched on below the nearest parent they share.</summary>
        public static bool With(Transform other, Transform t)
        {
            var shared = t;
            while (shared && !other.IsChildOf(shared)) shared = shared.parent;
            return Below(shared, t);
        }
    }
}
