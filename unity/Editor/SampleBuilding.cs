using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// A small three-storey building of plain cubes (slabs, walls and glass panes) under a
    /// <see cref="BreakableBuilding"/>, to try Rupture with: press Bake on it, press Play, and drop or
    /// throw anything heavy with a <see cref="RuptureProjectile"/> at it. Also a model of how to lay one
    /// out: pieces touch face to face, and the lowest slab stands on the ground.
    /// </summary>
    public static class SampleBuilding
    {
        /// <summary>Makes the sample building at a point of the open scene and returns its root.</summary>
        /// <param name="position">Where its base stands, world space.</param>
        /// <param name="storeys">How many storeys it has: three for the small building, ten or so for a tower.</param>
        /// <returns>The building, not baked yet.</returns>
        public static BreakableBuilding Create(Vector3 position, int storeys = 3)
        {
            var root = new GameObject("Sample Building");
            root.transform.position = position;
            var building = root.AddComponent<BreakableBuilding>();
            var glass = BreakableBuildingBaker.Preset("Glass");
            var stone = SampleParts.Sample("Sample Stone");
            var windowGlass = SampleParts.Sample("Sample Glass");

            const float W = 9f, D = 6f, H = 3f, wall = 0.25f, slab = 0.25f, pane = 0.03f;
            storeys = Mathf.Max(1, storeys);
            for (int f = 0; f < storeys; f++)
            {
                float y0 = f * (H + slab), wy = y0 + slab + H / 2f;
                Box(root, $"Slab {f}", new Vector3(0f, y0 + slab / 2f, 0f), new Vector3(W, slab, D), stone);
                Box(root, $"Back wall {f}", new Vector3(0f, wy, D / 2f - wall / 2f), new Vector3(W, H, wall), stone);
                Box(root, $"Left wall {f}", new Vector3(-W / 2f + wall / 2f, wy, 0f), new Vector3(wall, H, D - 2f * wall), stone);
                Box(root, $"Right wall {f}", new Vector3(W / 2f - wall / 2f, wy, 0f), new Vector3(wall, H, D - 2f * wall), stone);
                Box(root, $"Front pier left {f}", new Vector3(-W / 2f + 1.5f, wy, -D / 2f + wall / 2f), new Vector3(3f, H, wall), stone);
                Box(root, $"Front pier right {f}", new Vector3(W / 2f - 1.5f, wy, -D / 2f + wall / 2f), new Vector3(3f, H, wall), stone);
                var window = Box(root, $"Window {f}", new Vector3(0f, wy, -D / 2f + wall / 2f), new Vector3(3f, H, pane), windowGlass);
                if (glass) window.AddComponent<BreakableElement>().material = glass;
            }
            Box(root, "Roof", new Vector3(0f, storeys * (H + slab) + slab / 2f, 0f), new Vector3(W, slab, D), stone);
            return building;
        }

        static GameObject Box(GameObject root, string name, Vector3 centre, Vector3 size, Material material) => SampleParts.Box(root, name, centre, size, material);

        [MenuItem("GameObject/Rupture/Sample Building", false, 10)]
        static void Menu(MenuCommand command) => RuptureCreateMenu.Place(Create(Vector3.zero).gameObject, command);
    }
}
