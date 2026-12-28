using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A stand of the shooting range: a low platform with a sign over it that says what is on it.</summary>
    static class Booth
    {
        const float Wide = 4.7f, Deep = 3.4f, High = 3.45f, Post = 0.09f;        // m

        /// <summary>How high its platform is, m.</summary>
        internal const float Foot = 0.2f;

        /// <summary>Puts one up.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="at">Where, and turned so that its front (-Z) faces who shoots.</param>
        /// <param name="name">What is on it.</param>
        /// <param name="says">What it does when it is shot.</param>
        /// <returns>The top of its platform.</returns>
        internal static Transform Put(Transform under, Pose at, string name, string says)
        {
            var stand = Made.Place(under, $"Stand: {name}", at.position);
            stand.localRotation = at.rotation;
            Stock.Plinth(stand, new Vector3(0f, 0f, 0.1f), new Vector3(Wide, Foot, Deep));
            foreach (float x in new[] { -2.1f, 2.1f }) Stock.Solid(stand, new Vector3(x, Foot + High / 2f, 1.35f), new Vector3(Post, High, Post), "Steel");
            Stock.Solid(stand, new Vector3(0f, Foot + High + Post / 2f, 1.35f), new Vector3(4.29f, Post, Post), "Steel");
            Sign(stand, name, says);
            return Made.Place(stand, "On it", Vector3.up * Foot);
        }

        // A plate of cream with an orange edge, its words from the left.
        static void Sign(Transform stand, string name, string says)
        {
            const float wide = 3.6f, high = 0.82f, left = -wide / 2f, front = 1.265f;
            float at = Foot + High - high / 2f - 0.06f;
            Stock.Solid(stand, new Vector3(0f, at, 1.29f), new Vector3(wide, high, 0.04f), "Cream");
            Stock.Shown(stand, new Pose(new Vector3(left + 0.08f, at, 1.285f), Quaternion.identity), new Vector3(0.16f, high, 0.045f), "Orange");
            Words.Say(stand, name.ToUpperInvariant(), new Pose(new Vector3(left + 0.3f, at + 0.14f, front), Quaternion.identity), 0.36f, Style.Ink, true);
            Words.Say(stand, says, new Pose(new Vector3(left + 0.31f, at - 0.23f, front), Quaternion.identity), 0.15f, Style.Ink, true);
        }
    }
}
