using System;
using System.IO;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rupture.Showcase
{
    /// <summary>
    /// Makes the buildings of the showcase and bakes them. Each is put up from boxes with a Breakable Building on top, as anyone would in the
    /// Editor, baked, and kept as a prefab that holds the bake and its settings and nothing else.
    /// </summary>
    static class BuildingMaker
    {
        static readonly (string name, Func<GameObject> make, Action<BakedBuilding> set)[] all =
        {
            ("Open frame", FrameParts.Make, one =>
            {
                (one.strain, one.bending) = (true, true);
                (one.safety, one.raggedBreak, one.landingCrackReach) = (2f, 0.8f, 4f);
            }),
            ("Steel frame", SteelParts.Make, one => (one.strain, one.bending, one.safety) = (true, true, 1.8f)),
            ("Brick house", HouseParts.Tall, one => (one.largeToSmall, one.raggedBreak, one.crushDepth, one.landingCrackReach) = (true, 0.8f, 1.5f, 4f)),
            // Its walls carry it: whoever shoots them away has it come down.
            ("Range house", HouseParts.Low, one =>
            {
                (one.largeToSmall, one.strain, one.bending) = (true, true, true);
                (one.safety, one.raggedBreak, one.landingCrackReach) = (1.5f, 0.8f, 3f);
            }),
            ("Small building", () => Dressed(SampleBuilding.Create(Vector3.zero)), _ => { }),
            // (Its rubble breaks as often as it is hit: that has to be on as it is baked.)
            ("Tower", () => BreaksAgain(Dressed(SampleTower.Create(Vector3.zero, 5, 4, 3))), _ => { }),
            // Tall on a small foot: when it is struck out at one side it goes over, onto the next.
            ("Slim tower", () => Dressed(SampleTower.Create(Vector3.zero, 5, 1, 1)), one => (one.toppleTilt, one.toppleTurn, one.breakSpeed, one.landingCrackReach, one.raggedBreak) = (2f, 0.02f, 2f, 0f, 0.5f)),
            ("Low building", () => Dressed(SampleTower.Create(Vector3.zero, 2, 2, 2)), Shaken),
            ("High building", () => Dressed(SampleTower.Create(Vector3.zero, 6, 2, 2)), Shaken),
        };

        // One that follows its loads: the ground shakes, and what is asked for too much goes.
        static void Shaken(BakedBuilding one)
        {
            (one.largeToSmall, one.strain, one.bending) = (true, true, true);
            (one.safety, one.landingCrackReach) = (1.6f, 3f);
        }

        /// <summary>Makes all of them again.</summary>
        [MenuItem("Window/Rupture/Testing Hall/Bake Its Buildings")]
        internal static void MakeAll() => MakeOnly("");

        /// <summary>Makes one of them again, and leaves the others as they are.</summary>
        /// <param name="only">Its name; empty for all of them.</param>
        internal static void MakeOnly(string only)
        {
            string folder = Folder();
            Directory.CreateDirectory(folder);
            foreach (var (name, make, set) in all) if (only.Length == 0 || only == name) Make(folder, name, make, set);
            AssetDatabase.SaveAssets();
        }

        // Beside the looks they are made with, wherever the sample was put.
        static string Folder() => Path.GetDirectoryName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(Look("Concrete")))) + "/Buildings";

        static void Make(string folder, string name, Func<GameObject> make, Action<BakedBuilding> set)
        {
            var from = make();
            var made = new GameObject(name);
            try
            {
                string path = $"{folder}/{name} baked.asset";
                Alike.Share(from);
                var structure = BreakableBuildingBaker.Bake(from.GetComponent<BreakableBuilding>(), path);
                Alike.Compress(path);
                // (Its parts are in the bake: all that plays is this one component.)
                var player = made.AddComponent<BakedBuilding>();
                EditorUtility.CopySerialized(from.GetComponent<BakedBuilding>(), player);
                set(player);
                PrefabUtility.SaveAsPrefabAsset(made, $"{folder}/{name}.prefab");
                Debug.Log($"{name}: {StructureBaker.Describe(structure)}");
            }
            finally
            {
                Object.DestroyImmediate(from);
                Object.DestroyImmediate(made);
            }
        }

        // One of the package's own samples, in the looks of the hall.
        static GameObject Dressed(BreakableBuilding made)
        {
            foreach (var one in made.GetComponentsInChildren<MeshRenderer>())
                one.sharedMaterial = Look(one.sharedMaterial.name.Contains("Glass") ? "TowerGlass" : one.sharedMaterial.name.Contains("Stone") ? "Stone" : "Concrete");
            made.inside = Look("Broken");
            return made.gameObject;
        }

        static GameObject BreaksAgain(GameObject made)
        {
            made.GetComponent<BakedBuilding>().rubbleBreaks = true;
            return made;
        }

        /// <summary>One of the showcase's materials.</summary>
        /// <param name="name">Its name.</param>
        internal static Material Look(string name)
        {
            foreach (string id in AssetDatabase.FindAssets($"{name} t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                if (path.EndsWith($"/Art/Looks/{name}.mat", StringComparison.Ordinal)) return AssetDatabase.LoadAssetAtPath<Material>(path);
            }

            throw new FileNotFoundException($"The showcase has no look called {name}");
        }
    }
}
