using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Makes objects of the scene.</summary>
    static class Made
    {
        /// <summary>A place under another.</summary>
        /// <param name="under">That other.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Where, as seen from it.</param>
        internal static Transform Place(Transform under, string name, Vector3 at = default)
        {
            var made = new GameObject(name).transform;
            made.SetParent(under, false);
            made.localPosition = at;
            return made;
        }

        /// <summary>The same with a component on it.</summary>
        /// <typeparam name="T">The component.</typeparam>
        internal static T Of<T>(Transform under, string name, Vector3 at = default)
            where T : Component
            => Place(under, name, at).gameObject.AddComponent<T>();

        /// <summary>The same for a component that begins as soon as it is there: it is set first.</summary>
        /// <typeparam name="T">The component.</typeparam>
        /// <param name="under">What it is put under.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Where, as seen from it.</param>
        /// <param name="set">Sets it.</param>
        internal static T Of<T>(Transform under, string name, Vector3 at, Action<T> set)
            where T : Component
        {
            var place = Place(under, name, at).gameObject;
            place.SetActive(false);
            var made = place.AddComponent<T>();
            set(made);
            place.SetActive(true);
            return made;
        }
    }
}
