using System.Linq;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;

namespace Rupture.Tests
{
    /// <summary>Tests of what fields do to buildings: the fields, and the buildings they work on.</summary>
    public abstract class FieldBuildingTests : BakingTests
    {
        protected static RuptureField Field(Vector3 at, float radius, System.Action<RuptureField> set)
        {
            var go = new GameObject("Field");
            go.SetActive(false);
            go.transform.position = at;
            var field = go.AddComponent<RuptureField>();
            (field.radius, field.falloff, field.outward) = (radius, BlastFalloff.None, 0f);
            set(field);
            go.SetActive(true);
            return field;
        }

        protected static void Part(GameObject root, string name, Vector3 centre, Vector3 size, string material) =>
            TestScene.Part(root, name, centre, size).AddComponent<BreakableElement>().material = BreakableBuildingBaker.Preset(material);

        // Panels that stand on the ground side by side, 4 m apart, each by itself.
        protected static void Panels(params string[] materials)
        {
            var root = new GameObject("Panels");
            for (int i = 0; i < materials.Length; i++) Part(root, materials[i], new Vector3(i * 4f, 1f, 0f), new Vector3(3f, 2f, 0.2f), materials[i]);
            Bake(root.AddComponent<BreakableBuilding>());
        }

        // Storeys of steel columns under concrete floors.
        protected static void Frame(string name, Vector3 at, bool strain, int floors = 2, string columns = "Steel")
        {
            var root = new GameObject(name);
            root.transform.position = at;
            for (int floor = 0; floor < floors; floor++)
            {
                for (int i = 0; i < 4; i++) Part(root, $"Column {floor} {i}", new Vector3((i % 2 - 0.5f) * 4f, floor * 3.2f + 1.5f, (i / 2 - 0.5f) * 4f), new Vector3(0.25f, 3f, 0.25f), columns);
                Part(root, $"Floor {floor}", new Vector3(0f, floor * 3.2f + 3.1f, 0f), new Vector3(4.5f, 0.2f, 4.5f), "Concrete");
            }

            Bake(root.AddComponent<BreakableBuilding>());
            var player = root.GetComponent<BakedBuilding>();
            player.strain = player.bending = strain;
            player.safety = 2f;
        }

        protected static BakedBuilding Find(string name) => GameObject.Find(name).GetComponent<BakedBuilding>();

        // The share of an element's pieces that stand.
        protected static float Stands(BakedBuilding building, string element)
        {
            int m = System.Array.FindIndex(building.structure.elements, e => e.name == element);
            var (first, end) = building.structure.PiecesOf(m);
            return Enumerable.Range(first, end - first).Count(building.pieces.StandsYet) / (float)(end - first);
        }
    }
}
