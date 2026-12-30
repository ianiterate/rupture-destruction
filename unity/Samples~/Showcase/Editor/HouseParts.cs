using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Brick houses: a frame of concrete, bays of brick with windows in timber, a few walls inside, and a parapet on the roof.</summary>
    static class HouseParts
    {
        const float Footing = 0.2f, Storey = 3.2f, Bay = 4f, Slab = 4.2f, Thick = 0.25f;       // m

        // Which bays of each storey have a wall inside.
        static readonly int[][] walls = { new[] { 0, 1 }, new[] { -1, 1 }, new[] { -1, 0 }, new[] { 0, 1 } };

        /// <summary>The one of four storeys, with a hut on its roof.</summary>
        internal static GameObject Tall() => Make(4, true);

        /// <summary>The one of two storeys in the shooting range.</summary>
        internal static GameObject Low() => Make(2, false);

        static GameObject Make(int storeys, bool hut)
        {
            var site = new Site("Concrete", "Broken");
            Site.Part(site.Place("Ground", Vector3.zero), "Footing", Vector3.up * (Footing / 2f), new Vector3(12.6f, Footing, 8.6f), "Concrete");
            for (int storey = 0; storey < storeys; storey++)
            {
                float foot = Footing + storey * Storey;
                Frame(site.Place($"Storey {storey + 1}", Vector3.up * foot), storey);
                for (int x = -1; x <= 1; x++)
                {
                    var front = site.Place($"Front {storey + 1} {x}", new Vector3(x * Bay, foot, -Bay));
                    if (storey == 0 && x == 0) Door(front);
                    else Window(front);
                    Window(site.Place($"Back {storey + 1} {x}", new Vector3(x * Bay, foot, Bay), 180f));
                }

                foreach (float z in new[] { -2f, 2f })
                {
                    Window(site.Place($"Left {storey + 1}", new Vector3(-6f, foot, z), 90f));
                    Window(site.Place($"Right {storey + 1}", new Vector3(6f, foot, z), -90f));
                }
            }

            float top = Footing + storeys * Storey;
            Roof(site, top);
            if (hut) Hut(site, top);
            return site.Whole;
        }

        static void Frame(Transform under, int storey)
        {
            for (int x = 0; x < 4; x++) for (int z = -1; z <= 1; z++) Site.Part(under, $"Column {x} {z}", new Vector3(x * Bay - 6f, 1.5f, z * Bay), new Vector3(0.35f, 3f, 0.35f), "Concrete");
            for (int x = -1; x <= 1; x++) foreach (int z in new[] { -1, 1 }) Site.Part(under, $"Slab {x} {z}", new Vector3(x * 4.1f, 3.1f, z * 2.1f), new Vector3(x == 0 ? Bay : Slab, 0.2f, Slab), "Concrete");
            foreach (int x in walls[storey]) Site.Part(under, $"Wall {x}", new Vector3(x * Bay, 1.5f, 0f), new Vector3(3.65f, 3f, 0.12f), "Stone");
        }

        static void Brick(Transform under, string name, Vector3 at, Vector3 size) => Site.Part(under, name, at, size, "Brick", "Brick", "BrickInside");

        static void Painted(Transform under, string name, Vector3 at, Vector3 size, string paint = "Frame") => Site.Part(under, name, at, size, paint, "Timber", "Timber");

        // From the middle of a bay's foot; -Z is outside.
        static void Window(Transform bay)
        {
            Brick(bay, "Below", new Vector3(0f, 0.45f, 0f), new Vector3(3.65f, 0.9f, Thick));
            Brick(bay, "Above", new Vector3(0f, 2.815f, 0f), new Vector3(3.65f, 0.37f, Thick));
            Lintel(bay, 2.54f, 2.4f);
            foreach (int side in new[] { -1, 1 }) Brick(bay, $"Beside {side}", new Vector3(side * 1.5125f, 2.54f, 0f), new Vector3(0.625f, 0.18f, Thick));
            Site.Part(bay, "Sill", new Vector3(0f, 0.94f, -0.06f), new Vector3(1.9f, 0.08f, 0.36f), "Concrete");
            Painted(bay, "Frame top", new Vector3(0f, 2.415f, 0f), new Vector3(1.9f, 0.07f, 0.1f));
            Painted(bay, "Frame middle", new Vector3(0f, 1.68f, 0f), new Vector3(0.07f, 1.4f, 0.1f));
            foreach (int side in new[] { -1, 1 })
            {
                Brick(bay, $"Pier {side}", new Vector3(side * 1.3875f, 1.675f, 0f), new Vector3(0.875f, 1.55f, Thick));
                Painted(bay, $"Frame {side}", new Vector3(side * 0.915f, 1.68f, 0f), new Vector3(0.07f, 1.4f, 0.1f));
                Site.Part(bay, $"Pane {side}", new Vector3(side * 0.4575f, 1.68f, 0f), new Vector3(0.845f, 1.4f, 0.02f), "Pane", "Glass");
            }
        }

        // What carries the bricks over an opening.
        static void Lintel(Transform bay, float high, float wide) => Site.Part(bay, "Lintel", new Vector3(0f, high, -0.01f), new Vector3(wide, 0.18f, Thick + 0.02f), "Concrete");

        static void Door(Transform bay)
        {
            foreach (int side in new[] { -1, 1 }) Brick(bay, $"Pier {side}", new Vector3(side * 1.2375f, 1.15f, 0f), new Vector3(1.175f, 2.3f, Thick));
            Brick(bay, "Above", new Vector3(0f, 2.65f, 0f), new Vector3(3.65f, 0.7f, Thick));
            Painted(bay, "Door", new Vector3(0f, 1.15f, 0.03f), new Vector3(1.3f, 2.3f, 0.06f), "Door");
            Site.Part(bay, "Canopy", new Vector3(0f, 2.4f, -0.55f), new Vector3(1.9f, 0.12f, 0.85f), "Concrete");
        }

        static void Roof(Site site, float high)
        {
            var roof = site.Place("Roof", Vector3.up * high);
            foreach (int z in new[] { -1, 1 })
            {
                for (int x = -1; x <= 1; x++) Edge(roof, new Vector3(x * Bay, 0f, z * 4.05f), new Vector3(Bay, 0.6f, Thick), new Vector3(Bay, 0.08f, 0.36f));
                foreach (int x in new[] { -1, 1 }) Edge(roof, new Vector3(x * 6.05f, 0f, z * 1.9625f), new Vector3(Thick, 0.6f, 3.925f), new Vector3(0.36f, 0.08f, 3.87f));
            }
        }

        static void Hut(Site site, float high)
        {
            var hut = site.Place("Hut", new Vector3(-2f, high, 1.6f));
            foreach (int side in new[] { -1, 1 })
            {
                Brick(hut, $"Long side {side}", new Vector3(0f, 1.1f, side), new Vector3(2.6f, 2.2f, Thick));
                Brick(hut, $"Short side {side}", new Vector3(side * 1.175f, 1.1f, 0f), new Vector3(Thick, 2.2f, 1.75f));
            }

            Site.Part(hut, "Lid", new Vector3(0f, 2.29f, 0f), new Vector3(3f, 0.18f, 2.7f), "Concrete");
        }

        static void Edge(Transform roof, Vector3 at, Vector3 wall, Vector3 coping)
        {
            Brick(roof, "Parapet", at + Vector3.up * 0.3f, wall);
            Site.Part(roof, "Coping", new Vector3(at.x, 0.64f, coping.z > 1f ? Mathf.Sign(at.z) * 1.935f : at.z), coping, "Concrete");
        }
    }
}
