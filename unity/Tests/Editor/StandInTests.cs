using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A scene without a Rupture Manager is given one before its first blow. That may not get in the way of one that comes with another scene or with a prefab.</summary>
    public class StandInTests
    {
        const string Level = "Assets/RuptureTest_Level.unity", Prefab = "Assets/RuptureTest_Managed.prefab";

        [TearDown]
        public void TakeAway()
        {
            AssetDatabase.DeleteAsset(Level);
            AssetDatabase.DeleteAsset(Prefab);
        }

        static BreakableObject Wall(Vector3 at)
        {
            var go = TestScene.Cube("Wall", at, new Vector3(4f, 3f, 0.25f));
            var wall = go.AddComponent<BreakableObject>();
            wall.pieces = 60;
            wall.holdTogether = true;
            return wall;
        }

        static RuptureManager Own()
        {
            var manager = new GameObject("Own manager").AddComponent<RuptureManager>();
            manager.maxLoosePieces = 77;
            return manager;
        }

        static IEnumerator Waiting(BreakableObject wall)
        {
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !wall.PiecesWait;) yield return null;
            Assert.That(wall.PiecesWait, "its pieces wait");
        }

        static RuptureManager Only() => Object.FindObjectsByType<RuptureManager>().Single();

        [UnityTest]
        public IEnumerator TheManagerOfASceneThatIsLoadedLaterCounts()
        {
            TestScene.Empty();
            Wall(Vector3.up * 1.5f);
            Own();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Level);
            TestScene.Empty();
            yield return new EnterPlayMode();
            var here = Wall(new Vector3(10f, 1.5f, 0f));
            yield return Waiting(here);
            Assert.That(Only().maxLoosePieces, Is.Zero, "one was made for the scene");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Level, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            Assert.That(Only().maxLoosePieces, Is.EqualTo(77), "and gives way");
            Assert.That(RuptureManager.Instance, Is.SameAs(Only()));
            foreach (var wall in Object.FindObjectsByType<BreakableObject>()) yield return Waiting(wall);

            // (The scene goes again, and its manager with it: what stays still breaks.)
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(Level));
            yield return null;
            here.Strike(here.transform.position, Vector3.forward * 5f, here.BreakEnergy * 0.3f);
            Assert.That(here.IsBroken && here.Pieces.Count > 0);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(Only().maxLoosePieces, Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator TheManagerInAPrefabCounts()
        {
            TestScene.Empty();
            var made = new GameObject("Level part");
            Wall(Vector3.up * 1.5f).transform.SetParent(made.transform, true);
            Own().transform.SetParent(made.transform, true);
            PrefabUtility.SaveAsPrefabAsset(made, Prefab);
            TestScene.Empty();
            yield return new EnterPlayMode();
            yield return Waiting(Wall(new Vector3(10f, 1.5f, 0f)));
            var part = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            yield return null;
            Assert.That(Only().maxLoosePieces, Is.EqualTo(77));
            var wall = part.GetComponentInChildren<BreakableObject>();
            yield return Waiting(wall);
            wall.Strike(wall.transform.position, Vector3.forward * 5f, wall.BreakEnergy * 0.3f);
            Assert.That(wall.IsBroken && wall.Pieces.Count > 0);
            yield return null;
            Assert.That(RuptureManager.Instance, Is.SameAs(part.GetComponentInChildren<RuptureManager>()));
            yield return new ExitPlayMode();
        }
    }
}
