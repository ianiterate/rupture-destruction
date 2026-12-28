using Rupture.Baked;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// The buildings that are made for the testing hall. Each is a prefab with its bake, as in any project; Window > Rupture > Testing Hall >
    /// Bake Its Buildings makes them again.
    /// </summary>
    static class Frames
    {
        /// <summary>How many bays the open frame is wide and deep.</summary>
        internal const int Across = 3, Deep = 2;

        /// <summary>How far apart its columns stand, m.</summary>
        internal const float Apart = 4.6f;

        /// <summary>Half as wide and half as deep as the open frame is, from the middle of a corner column.</summary>
        internal static Vector3 Corner => new(Across * Apart / 2f, 0f, Deep * Apart / 2f);

        /// <summary>Puts one up.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="name">Its name.</param>
        /// <param name="at">Where its foot goes.</param>
        internal static BakedBuilding Raise(Transform under, string name, Vector3 at)
        {
            var made = Object.Instantiate(Stores.Get<GameObject>(name), under, false);
            made.name = name;
            made.transform.localPosition = at;
            return made.GetComponent<BakedBuilding>();
        }
    }
}
