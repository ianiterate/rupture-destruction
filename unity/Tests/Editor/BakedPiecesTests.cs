using System.Collections;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>An object cut in the Editor and saved: in play it breaks into the saved pieces and cuts nothing.</summary>
    public class BakedPiecesTests
    {
        const string Path = "Assets/__RuptureTest_Pieces.asset";

        [TearDown]
        public void RemoveAsset()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) AssetDatabase.DeleteAsset(Path);
        }

        static BreakableObject Cube(string name, Vector3 at, bool held)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = at;
            cube.transform.localScale = new Vector3(2f, 1f, 0.5f);
            var breakable = cube.AddComponent<BreakableObject>();
            breakable.pieces = 20;
            breakable.holdTogether = held;
            breakable.pieceLife = 0f;
            return breakable;
        }

        [Test]
        public void ASavedCutStillFitsAMeshKeptInTheSceneAfterTheSceneIsOpenedAgain()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var whole = Cube("Made", new Vector3(0f, 0.5f, 0f), false);
            // A mesh made by a script: it is in no asset, so the saved cut cannot point at it once the scene is reopened.
            var filter = whole.GetComponent<MeshFilter>();
            var made = Object.Instantiate(filter.sharedMesh);
            filter.sharedMesh = made;
            var baked = BreakableObjectBaker.Bake(whole, Path);
            Assert.That(baked.Fits(made, whole.transform.lossyScale));
            baked.source = null;   // what reopening the scene leaves
            Assert.That(baked.Fits(made, whole.transform.lossyScale), "known by its vertex count and bounds");
            var other = Object.Instantiate(made);
            var vertices = other.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] *= 1.5f;
            other.vertices = vertices; other.RecalculateBounds();
            Assert.That(baked.Fits(other, whole.transform.lossyScale), Is.False, "another shape does not fit");
            Object.DestroyImmediate(other);
        }

        [UnityTest]
        public IEnumerator ASavedCutIsUsedAsItIsAndNothingIsCutInPlay()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var whole = Cube("Whole", new Vector3(0f, 0.5f, 0f), false);
            var baked = BreakableObjectBaker.Bake(whole, Path);
            Assert.That(baked, Is.Not.Null);
            Assert.That(baked.Count, Is.InRange(10, 30));
            Assert.That(whole.baked, Is.EqualTo(baked), "the object uses what was saved");
            Assert.That(BreakableObjectBaker.UpToDate(whole));
            whole.pieces = 30;
            Assert.That(BreakableObjectBaker.UpToDate(whole), Is.False, "a changed setting makes the saved cut out of date");
            whole.pieces = 20;
            Assert.That(BreakableObjectBaker.UpToDate(whole));
            // Saving again keeps the asset and replaces what is in it.
            Assert.That(BreakableObjectBaker.Bake(whole), Is.EqualTo(baked));
            Assert.That(AssetDatabase.GetAssetPath(whole.baked), Is.EqualTo(Path));
            int inAsset = AssetDatabase.LoadAllAssetsAtPath(Path).Length;
            Assert.That(inAsset, Is.LessThanOrEqualTo(1 + 2 * baked.Count), "the old pieces do not pile up in the asset");
            // The same mesh, scale and settings share one saved cut; another scale does not fit it.
            Cube("Held", new Vector3(5f, 0.5f, 0f), true).baked = baked;
            var other = Cube("Other scale", new Vector3(10f, 0.5f, 0f), false);
            other.transform.localScale = Vector3.one;
            other.baked = baked;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Other scale: its saved cut"));
            yield return new EnterPlayMode();
            baked = AssetDatabase.LoadAssetAtPath<BakedPieces>(Path);
            foreach (string name in new[] { "Whole", "Held" })
            {
                var breakable = GameObject.Find(name).GetComponent<BreakableObject>();
                Assert.That(breakable.UsesBaked, $"{name}: the saved cut is its cut from the first frame");
                Vector3 at = breakable.transform.position;
                breakable.Break(at, Vector3.zero, breakable.BreakEnergy * 100f);
                Assert.That(breakable.IsBroken);
                var pieces = Object.FindObjectsByType<MeshFilter>();
                int mine = 0;
                foreach (var f in pieces)
                    if (f.gameObject != breakable.gameObject && Vector3.Distance(f.transform.position, at) < 0.01f && System.Array.IndexOf(baked.meshes, f.sharedMesh) >= 0) mine++;
                Assert.That(mine, Is.EqualTo(baked.Count), $"{name}: every piece wears a saved mesh");
                if (!breakable.holdTogether)
                {
                    float mass = 0f;
                    foreach (var p in breakable.Pieces) mass += p.mass;
                    Assert.That(mass, Is.EqualTo(breakable.Mass).Within(breakable.Mass * 0.02f), "the pieces weigh what the cube did");
                }
                breakable.Restore();
                yield return null;
                Assert.That(breakable.IsBroken, Is.False);
                breakable.Break(at, Vector3.zero, breakable.BreakEnergy * 100f);
                Assert.That(breakable.IsBroken, $"{name}: breaks again after being put back");
                Object.Destroy(breakable.gameObject);
            }
            yield return null;
            foreach (var m in baked.meshes) Assert.That(m, "a destroyed object leaves the saved meshes alone");

            var unfit = GameObject.Find("Other scale").GetComponent<BreakableObject>();
            Assert.That(unfit.UsesBaked, Is.False, "pieces cut for another scale are not used");
            yield return TestScene.Seconds(0.5f);
            unfit.Break(unfit.transform.position, Vector3.zero);
            Assert.That(unfit.IsBroken, "it is cut in play instead");
            yield return new ExitPlayMode();
        }
    }
}
