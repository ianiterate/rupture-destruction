using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Five storeys of a frame of steel, with floors and panels of concrete and panes of glass: what a fire under it brings down.</summary>
    static class SteelParts
    {
        const int Storeys = 5;
        const float Storey = 3.4f;

        /// <summary>Puts it up.</summary>
        internal static GameObject Make()
        {
            var site = new Site("Steel", "Iron");
            for (int storey = 0; storey < Storeys; storey++)
            {
                var under = site.Place($"Storey {storey + 1}", Vector3.up * (storey * Storey));
                for (int x = 0; x < 4; x++) for (int z = -1; z <= 1; z++) Site.Part(under, $"Column {x} {z}", new Vector3(x * 4f - 6f, 1.5f, z * 4f), new Vector3(0.26f, 3f, 0.26f), "Iron");
                for (int x = -1; x <= 1; x++) Bay(under, x);
                foreach (float x in new[] { -6f, 6f })
                    foreach (float z in new[] { -2f, 2f })
                    {
                        Site.Part(under, "End panel", new Vector3(x, 0.5f, z), new Vector3(0.14f, 1f, 3.74f), "Concrete", "Concrete", "Broken");
                        Site.Part(under, "End window", new Vector3(x, 2.1f, z), new Vector3(0.03f, 2.2f, 3.74f), "Glass", "Glass");
                    }
            }

            return site.Whole;
        }

        static void Bay(Transform under, int x)
        {
            for (int z = -1; z <= 1; z++) Site.Part(under, $"Beam {x} {z}", new Vector3(x * 4f, 3.1f, z * 4f), new Vector3(4f, 0.2f, 0.22f), "Iron");
            foreach (int z in new[] { -1, 1 })
            {
                Site.Part(under, $"Floor {x} {z}", new Vector3(x * 4.15f, 3.3f, z * 2.15f), new Vector3(x == 0 ? 4f : 4.3f, 0.2f, 4.3f), "Concrete", "Concrete", "Broken");
                Site.Part(under, $"Panel {x} {z}", new Vector3(x * 4f, 0.5f, z * 4f), new Vector3(3.74f, 1f, 0.14f), "Concrete", "Concrete", "Broken");
                Site.Part(under, $"Window {x} {z}", new Vector3(x * 4f, 2f, z * 4f), new Vector3(3.74f, 2f, 0.03f), "Glass", "Glass");
            }
        }
    }
}
