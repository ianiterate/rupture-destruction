using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A cut worked out in the background: whoever waits for it hears of it, and one that is called off leaves nothing behind.</summary>
    public class SliceSoonTests
    {
        static readonly int[] Missed = { 0 }, MissedThenCut = { 0, 2 };

        static BreakableObject Cube(Vector3 at)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = at;
            var b = cube.AddComponent<BreakableObject>();
            b.pieces = 8;
            return b;
        }

        static IEnumerator Until(System.Func<bool> done, float atMost = 3f)
        {
            float until = Time.realtimeSinceStartup + atMost;
            while (!done() && Time.realtimeSinceStartup < until) yield return null;
        }

        [UnityTest]
        public IEnumerator ACutThatHitsNothingIsHeardOfToo()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var beside = new Plane(Vector3.up, new Vector3(0f, 9f, 0f));
            var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.transform.position = new Vector3(0f, 9f, 0f);
            foreach (int way in new[] { 0, 1, 2 })
            {
                var cube = Cube(Vector3.zero);
                var told = new List<int>();
                cube.Sliced += (_, parts) => told.Add(parts.Count);
                // A plane that misses, a shape that misses, and a cut that finds the object broken by a blow.
                bool started = way switch
                {
                    0 => cube.SliceSoon(beside),
                    1 => cube.CutSoon(shape.GetComponent<MeshFilter>().sharedMesh, shape.transform.localToWorldMatrix),
                    _ => cube.SliceSoon(new Plane(Vector3.up, Vector3.zero)),
                };
                Assert.That(started, $"way {way}");
                if (way == 2) cube.Break(Vector3.zero, Vector3.zero);
                Assert.That(told, Is.Empty, "never before the call has come back");
                yield return Until(() => told.Count > 0);
                yield return null;
                Assert.That(told, Is.EqualTo(Missed), $"way {way}: once, with no parts");
                Assert.That(cube.IsBroken, Is.EqualTo(way == 2));
                if (way < 2)
                {
                    Assert.That(cube.SliceSoon(new Plane(Vector3.up, Vector3.zero)), "and it can be cut after that");
                    yield return Until(() => told.Count > 1);
                    Assert.That(told, Is.EqualTo(MissedThenCut));
                }
                foreach (var b in Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Include)) Object.Destroy(b.gameObject);
                yield return null;
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ACutThatIsCalledOffNeverLandsAndTheNextOneDoes()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var middle = new Plane(Vector3.up, Vector3.zero);
            foreach (string how in new[] { "the object", "the component", "restored", "all restored", "broken and restored" })
            {
                var cube = Cube(Vector3.zero);
                int told = 0;
                cube.Sliced += (_, _) => told++;
                Assert.That(cube.SliceSoon(middle));
                switch (how)
                {
                    case "the object": cube.gameObject.SetActive(false); cube.gameObject.SetActive(true); break;
                    case "the component": cube.enabled = false; cube.enabled = true; break;
                    case "restored": cube.Restore(); break;
                    case "all restored": Assert.That(BreakableObject.RestoreAll(), Is.Zero); break;
                    default: cube.Break(Vector3.zero, Vector3.zero); cube.Restore(); break;
                }
                yield return Until(() => told > 0, 0.4f);
                Assert.That(told, Is.Zero, $"{how}: called off");
                Assert.That(cube.IsBroken, Is.False, how);
                Assert.That(cube.SliceSoon(middle), $"{how}: it can be sliced again");
                yield return Until(() => told > 0);
                Assert.That(told, Is.EqualTo(1), how);
                Assert.That(cube.IsBroken, how);
                foreach (var b in Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Include)) Object.Destroy(b.gameObject);
                yield return null;
            }
            yield return new ExitPlayMode();
        }
    }
}
