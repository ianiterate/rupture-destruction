using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A traffic cone, light enough for the wind to take.</summary>
    static class Cone
    {
        const float High = 0.78f, Foot = 0.44f, Thick = 0.045f;     // m

        /// <summary>Puts one there.</summary>
        /// <param name="under">What it belongs to.</param>
        /// <param name="at">Where it stands.</param>
        internal static void Put(Transform under, Vector3 at)
        {
            var made = Loose.Put(under, "Cone", at, 3f);
            var shape = new Shape().Box(Paints.Plain(Style.Hex("1b1c1f"), 0.85f), Vector3.up * (Thick / 2f), new Vector3(Foot, Thick, Foot));
            shape.Turn(Paints.Steel(Style.Orange, 0.5f), new Vector3[] { new(Thick, 0f), new(Thick, 0.17f), new(Thick + 0.02f, 0.155f), new(High - 0.012f, 0.03f), new(High, 0.022f), new(High, 0f) }, 36);
            // (Two bands of cream, a hair over the orange.)
            foreach (var (low, high) in new[] { (0.27f, 0.42f), (0.52f, 0.6f) }) shape.Turn(Paints.Steel(Style.Cream, 0.35f), new Vector3[] { new(low, Wide(low)), new(low, Wide(low) + 0.003f), new(high, Wide(high) + 0.003f), new(high, Wide(high)) }, 36);
            shape.On(made.gameObject);
            // (Its foot is square, as is what it is struck by: the round of it does not show.)
            var hull = made.gameObject.AddComponent<MeshCollider>();
            hull.convex = true;
            hull.sharedMesh = new Shape().Turn(null, new Vector3[] { new(0f, 0f, 1f), new(0f, Foot / 2f, 1f), new(Thick, Foot / 2f, 1f), new(High, 0.03f, 1f), new(High, 0f, 1f) }, 8).Make("Cone");
        }

        static float Wide(float at) => Mathf.Lerp(0.155f, 0.03f, (at - Thick - 0.02f) / (High - Thick - 0.032f));
    }
}
