using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A cut saved or a building baked while it is switched off has all that is switched on below it, and a building that was never switched on takes no blows.</summary>
    public class SwitchedOffTests : BakingTests
    {
        static readonly string[] Baked = { "Wall", "Lintel", "Tile" };
        const string CutPath = "Assets/__RuptureTest_Switched.asset";

        [TearDown]
        public void RemoveCut() => AssetDatabase.DeleteAsset(CutPath);

        [UnityTest]
        public IEnumerator ACutSavedWhileSwitchedOffHasItsDecoration([Values(false, true)] bool byParent)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var room = new GameObject("Room");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Iced";
            cube.transform.SetParent(room.transform);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            cube.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader ? shader : Shader.Find("Standard")) { name = "Dough" };
            foreach (string name in new[] { "Pearl", "Left out" })
            {
                var pearl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pearl.name = name;
                pearl.GetComponent<MeshRenderer>().sharedMaterial = new Material(cube.GetComponent<MeshRenderer>().sharedMaterial) { name = name };
                pearl.transform.SetParent(cube.transform);
                pearl.transform.localPosition = new Vector3(name == "Pearl" ? 0.2f : -0.2f, 0.5f, 0f);
                pearl.transform.localScale = Vector3.one * 0.1f;
                pearl.AddComponent<BreakableDecoration>();
                pearl.SetActive(name == "Pearl");
            }
            var b = cube.AddComponent<BreakableObject>();
            b.keepSurface = true; b.holdTogether = false; b.pieces = 8;
            var off = byParent ? room : cube;
            off.SetActive(false);
            BreakableObjectBaker.Bake(b, CutPath);
            off.SetActive(true);
            Assert.That(BreakableObjectBaker.UpToDate(b), "switching it on changes nothing");
            yield return new EnterPlayMode();
            b = Object.FindAnyObjectByType<BreakableObject>();
            b.Break(b.transform.position, Vector3.zero);
            var worn = new HashSet<string>(b.Pieces.SelectMany(p => p.GetComponent<MeshRenderer>().sharedMaterials).Where(m => m).Select(m => m.name));
            Assert.That(worn.Contains("Pearl"), "it is on a piece");
            Assert.That(worn.Contains("Left out"), Is.False, "what is switched off below it is not");
            yield return new ExitPlayMode();
        }

        [Test]
        public void ABuildingBakedWhileSwitchedOffIsTheSame([Values(false, true)] bool byParent)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var street = new GameObject("Street");
            var root = new GameObject("House").AddComponent<BreakableBuilding>();
            root.transform.SetParent(street.transform);
            GameObject Box(string name, Vector3 at, Vector3 size)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(root.transform);
                go.transform.position = at;
                go.transform.localScale = size;
                return go;
            }
            Box("Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f));
            Box("Lintel", new Vector3(0f, 3.25f, 0f), new Vector3(4f, 0.5f, 0.3f));
            Box("Wall left out", new Vector3(0f, 1.5f, 5f), new Vector3(4f, 3f, 0.3f)).SetActive(false);
            Box("Tile", new Vector3(1f, 1.5f, -0.17f), new Vector3(0.3f, 0.2f, 0.04f)).AddComponent<BreakableDecoration>();
            var off = Box("Tile left out", new Vector3(-1f, 1.5f, -0.17f), new Vector3(0.3f, 0.2f, 0.04f));
            off.AddComponent<BreakableDecoration>();
            off.SetActive(false);
            var foundation = new GameObject("Foundation").AddComponent<RuptureFoundation>();
            foundation.transform.SetParent(street.transform);
            foundation.transform.position = new Vector3(0f, 3.25f, 0f);

            string Gathered()
            {
                BreakableBuildingBaker.Gather(root, out var elements, out var joints, out _);
                return string.Join(", ", elements.Select(e => $"{e.name} {e.anchor} {e.decorations?.Count ?? 0}")) + $", {joints.Count} joints";
            }
            string on = Gathered();
            Debug.Log("SHAPE switched on: " + on);
            Assert.That(on, Does.StartWith("Wall False 1, Lintel True 0"));
            (byParent ? street : root.gameObject).SetActive(false);
            // (With only the building off, the foundation beside it is still there.)
            Assert.That(Gathered(), Is.EqualTo(on));
            Assert.That(Bake(root), Is.Not.Null);
            Assert.That(root.bakedFrom.Select(g => g.name), Is.EquivalentTo(Baked));
            string Print()
            {
                BreakableBuildingBaker.Gather(root, out _, out _, out var from);
                return BreakableBuildingBaker.Fingerprint(root, from);
            }
            string whileOff = Print();
            (byParent ? street : root.gameObject).SetActive(true);
            Assert.That(Print(), Is.EqualTo(whileOff), "switching it on does not make the bake out of date");
        }

        [Test]
        public void ABuildingThatDoesNotStandYetTakesNoBlows()
        {
            TestScene.Empty();
            var building = new GameObject("House").AddComponent<BakedBuilding>();
            Assert.That(building.Break(Vector3.up, 5f, Vector3.right), Is.Zero);
            Assert.That(building.Blast(Vector3.up, 1e6f), Is.Zero);
            Assert.That(building.Remove(Vector3.up, 5f), Is.Zero);
            Assert.That(building.RemoveBox(Vector3.up, Quaternion.identity, Vector3.one), Is.Zero);
            Assert.That(building.Slice(Vector3.up, Vector3.right, Vector3.forward, 50f), Is.Zero);
            Assert.That(building.Census(), Is.EqualTo("not standing"));
        }
    }
}
