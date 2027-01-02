using System;
using Rupture;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>The brick scenes of the benchmark, as prefabs. Each is set as somebody gets it who adds it in the Editor.</summary>
static class BenchTemplates
{
    static string folder;

    /// <summary>Makes them all.</summary>
    /// <param name="to">The folder in the project.</param>
    /// <param name="walls">Only the walls.</param>
    internal static GameObject[] Make(string to, bool walls)
    {
        folder = to;
        if (walls) return new[] { Wall(false), Wall(true) };
        return new[] { BrickTower(), Mill(), House(), Wall(false), Wall(true) };
    }

    static RuptureMaterial Of(string name) => BreakableBuildingBaker.Preset(name);

    // (By name: the version before it had no such setting, and is measured with the same scenes.)
    static void AsAdded(Component one) => one.GetType().GetField("looseBricksFall")?.SetValue(one, true);

    static GameObject Kept(BreakableBuilding building, string name)
    {
        AsAdded(building.GetComponent<BakedBuilding>());
        BreakableBuildingBaker.Bake(building, $"{folder}/{name}.asset");
        return Kept(building.gameObject, name);
    }

    static GameObject Kept(GameObject one, string name)
    {
        var kept = PrefabUtility.SaveAsPrefabAsset(one, $"{folder}/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(one);
        return kept;
    }

    // The sample tower with everything of brick: the worst that can be.
    static GameObject BrickTower()
    {
        var tower = SampleTower.Create(Vector3.zero);
        tower.material = Of("Brick");
        return Kept(tower, "bricks");
    }

    // Four outer walls of brick, 24 x 14 m and 15 m high, that run past concrete floors on concrete columns.
    static GameObject Mill()
    {
        var mill = Building("mill");
        for (int f = 0; f < 5; f++)
        {
            float y = f * 3f;
            for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) Box(mill, new Vector3(-10f + 4f * i, y + 1.5f, s * 7f), new Vector3(4f, 3f, 0.4f), true);
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Box(mill, new Vector3(s * 11.8f, y + 1.5f, -5.1f + 3.4f * i), new Vector3(0.4f, 3f, 3.4f), true);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Box(mill, new Vector3(-9f + 6f * i, y + 1.4f, -4f + 8f * k), new Vector3(0.4f, 2.8f, 0.4f), false);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) Box(mill, new Vector3(-8.7f + 5.8f * i, y + 2.9f, -3.4f + 6.8f * k), new Vector3(5.8f, 0.2f, 6.8f), false);
        }

        return Kept(mill, "mill");
    }

    // Two storeys of 8 x 6 m: a concrete frame with panels of brick between it, as people build most.
    static GameObject House()
    {
        var house = Building("house");
        for (int f = 0; f < 2; f++)
        {
            float y = f * 2.6f;
            for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) Box(house, new Vector3(-3.85f + 3.85f * i, y + 1.2f, s * 2.85f), new Vector3(0.3f, 2.4f, 0.3f), false);
            for (int i = 0; i < 2; i++) foreach (int s in new[] { -1, 1 }) Box(house, new Vector3(-1.925f + 3.85f * i, y + 1.2f, s * 2.85f), new Vector3(3.55f, 2.4f, 0.24f), true);
            foreach (int s in new[] { -1, 1 }) Box(house, new Vector3(s * 3.85f, y + 1.2f, 0f), new Vector3(0.24f, 2.4f, 5.4f), true);
            for (int i = 0; i < 2; i++) Box(house, new Vector3(-2f + 4f * i, y + 2.5f, 0f), new Vector3(4f, 0.2f, 6f), false);
        }

        return Kept(house, "house");
    }

    static BreakableBuilding Building(string name)
    {
        var building = new GameObject(name).AddComponent<BreakableBuilding>();
        building.pieceMass = 300f;
        building.material = Of("Concrete");
        if (!building.GetComponent<BakedBuilding>()) building.gameObject.AddComponent<BakedBuilding>();
        return building;
    }

    static void Box(BreakableBuilding of, Vector3 at, Vector3 size, bool brick)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(of.transform);
        box.transform.localPosition = at;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = GraphicsSettings.defaultRenderPipeline.defaultMaterial;
        if (brick) box.AddComponent<BreakableElement>().material = Of("Brick");
    }

    // A wall of 4 x 3 m and 25 cm: of brick, or tiles on plaster on brick (null where the version has no such walls).
    static GameObject Wall(bool layered)
    {
        var kind = layered ? Type.GetType("Rupture.BreakableLayers, Rupture") : typeof(BreakableObject);
        if (kind == null) return null;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.localScale = new Vector3(4f, 3f, 0.25f);
        wall.GetComponent<MeshRenderer>().sharedMaterial = GraphicsSettings.defaultRenderPipeline.defaultMaterial;
        wall.SetActive(false);
        var one = wall.AddComponent(kind);
        if (one is BreakableObject brick)
        {
            brick.material = Of("Brick");
            brick.pieces = 400;
            brick.holdTogether = true;
            brick.ownStyle = true;
            brick.style.pattern = FracturePattern.Bricks;
            AsAdded(brick);
        }

        return Kept(wall, layered ? "layers" : "wall");
    }
}
