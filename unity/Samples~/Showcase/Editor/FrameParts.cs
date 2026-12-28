using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Columns, beams and floors of concrete, three storeys, open on all sides: a building whose loads can be seen.</summary>
    static class FrameParts
    {
        const int Storeys = 3;
        const float High = 2.7f, Column = 0.36f, Beam = 0.4f, Slab = 0.2f, Rim = 0.4f, Footing = 0.2f;      // m

        /// <summary>Puts it up.</summary>
        internal static GameObject Make()
        {
            var site = new Site("Concrete", "Broken");
            var half = Frames.Corner;
            Site.Part(site.Place("Ground", Vector3.zero), "Footing", Vector3.up * (Footing / 2f), new Vector3(2f * half.x + 1f, Footing, 2f * half.z + 1f), "Concrete");
            for (int storey = 0; storey < Storeys; storey++)
            {
                var under = site.Place($"Storey {storey + 1}", Vector3.up * (Footing + storey * (High + Beam + Slab)));
                for (int z = 0; z <= Frames.Deep; z++) Row(under, z, z * Frames.Apart - half.z);
                for (int x = 0; x < Frames.Across; x++)
                    for (int z = 0; z < Frames.Deep; z++)
                    {
                        var ((atX, wide), (atZ, deep)) = (Between(x, Frames.Across, Rim), Between(z, Frames.Deep, Rim));
                        Site.Part(under, $"Floor {x} {z}", new Vector3(atX, High + Beam + Slab / 2f, atZ), new Vector3(wide, Slab, deep), "Concrete");
                    }
            }

            return site.Whole;
        }

        // Columns side by side, and the beams that lie on them.
        static void Row(Transform under, int row, float z)
        {
            for (int x = 0; x <= Frames.Across; x++) Site.Part(under, $"Column {x} {row}", new Vector3(x * Frames.Apart - Frames.Corner.x, High / 2f, z), new Vector3(Column, High, Column), "Concrete");
            for (int x = 0; x < Frames.Across; x++)
            {
                var (at, length) = Between(x, Frames.Across, Column / 2f);
                Site.Part(under, $"Beam {x} {row}", new Vector3(at, High + Beam / 2f, z), new Vector3(length, Beam, Column), "Concrete");
            }
        }

        // From one line of the grid to the next, and beyond it by the rim at the outside.
        static (float middle, float length) Between(int bay, int bays, float rim)
        {
            float half = bays * Frames.Apart / 2f, from = bay * Frames.Apart - half - (bay == 0 ? rim : 0f), to = (bay + 1) * Frames.Apart - half + (bay == bays - 1 ? rim : 0f);
            return ((from + to) / 2f, to - from);
        }
    }
}
