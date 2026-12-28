// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Gets rid of what Rupture made itself: Unity keeps a mesh, a material or a hidden object made in code until its maker destroys it.</summary>
    static class Disposal
    {
        /// <summary>Destroys something, in play and in an Editor preview alike. Nothing happens if there is nothing left of it.</summary>
        /// <param name="made">The mesh, material, texture or object.</param>
        internal static void Destroy(Object made)
        {
            if (!made) return;
            if (Application.isPlaying) Object.Destroy(made);
            else Object.DestroyImmediate(made);
        }

        /// <summary>Destroys what is kept in a field, and empties the field.</summary>
        /// <typeparam name="T">The kind of thing.</typeparam>
        /// <param name="kept">The field.</param>
        internal static void Drop<T>(ref T kept)
            where T : Object
        {
            Destroy(kept);
            kept = null;
        }
    }
}
