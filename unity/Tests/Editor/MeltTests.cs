using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What melts runs out as a liquid that weighs what it weighed, and sets where it lies.</summary>
    public class MeltTests
    {
        const float Step = 0.02f;

        static GameObject Cube(string name, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = at;
            go.transform.localScale = size;
            return go;
        }

        static MeltableObject Block()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
            var one = Cube("Block", Vector3.up * 0.6f, Vector3.one * 1.2f).AddComponent<MeltableObject>();
            one.drops = 1200;
            Physics.SyncTransforms();
            return one;
        }

        // A torch at its right side, for so long. (As the preview does it: no Play mode needed.)
        static void Burn(MeltableObject one, HotMesh hot, Vector3 torch, float radius, float seconds, float temperature = 2400f)
        {
            var frame = Matrix4x4.TRS(one.transform.position, one.transform.rotation, Vector3.one);
            for (int i = 0; i < seconds / Step; i++)
            {
                hot.Take();
                if (temperature > 0f) hot.Warm(frame.inverse.MultiplyPoint3x4(torch), radius, temperature, Step, one.Matter.Heat);
                hot.Step(one, one.gameObject.scene.GetPhysicsScene(), frame, 0f, Step);
            }
            hot.Take();
            hot.Follow();
        }

        static (float solidAt, float weight, float lowest, float farthest, int sum) Look(HotMesh hot)
        {
            float x = 0f, solid = 0f, weight = 0f, lowest = float.MaxValue, farthest = 0f;
            int sum = 17;
            for (int i = 0; i < hot.Drops.Count; i++)
            {
                if (hot.Drops.State[i] == MeltJob.Gone) continue;
                Vector3 at = hot.Drops.At[i];
                weight += hot.Drops.Mass[i];
                lowest = Mathf.Min(lowest, at.y);
                farthest = Mathf.Max(farthest, new Vector2(at.x, at.z).magnitude);
                sum = unchecked(sum * 31 + at.GetHashCode());
                if (hot.Drops.State[i] == MeltJob.Solid) { x += at.x; solid++; }
            }
            return (x / Mathf.Max(1f, solid), weight, lowest, farthest, sum);
        }

        [Test]
        public void WhatMeltsWeighsWhatItWeighedAndGoesFromTheHotSide()
        {
            var one = Block();
            var torch = new Vector3(0.9f, 0.7f, 0f);
            Assert.That(HotMesh.TryMake(one, out var hot), Is.True);
            using (hot)
            {
                one.Hold(hot.Lattice, one.gameObject.scene.GetPhysicsScene());
                Burn(one, hot, torch, 1.6f, 3f);
                Assert.That(hot.Drops, Is.Not.Null);
                Assert.That(hot.Melted, Is.EqualTo(0f).Within(0.02f), "it has only just got that hot");
                float whole = Look(hot).weight;
                Assert.That(whole * Mathf.Pow(hot.Drops.Grid.Spacing, 3f), Is.EqualTo(1.2f * 1.2f * 1.2f).Within(0.02f), "the drops together are as large as the block");
                Burn(one, hot, torch, 1.6f, 5f);
                var now = Look(hot);
                Assert.That(hot.Melted, Is.InRange(0.12f, 0.75f));
                Assert.That(now.weight, Is.EqualTo(whole).Within(whole * 0.001f), "and stay so");
                Assert.That(now.solidAt, Is.LessThan(-0.05f), "it is eaten from the side of the torch");
                Assert.That(now.lowest, Is.GreaterThan(-0.01f), "and runs over the floor, not through it");
                Assert.That(now.farthest, Is.InRange(1f, 4f), "out from under the block, and not all over the place");
                Assert.That(hot.TryGetPoolBounds(out var pool), Is.True);
                Assert.That(pool.max.y, Is.LessThan(1.5f));
                Assert.That(hot.Mesh.bounds.max.x, Is.LessThan(0.55f), "the skin has drawn back with it");
                // Without the torch it sets.
                Burn(one, hot, torch, 1.6f, 25f, 0f);
                Assert.That(hot.Runs, Is.False);
                Assert.That(Look(hot).weight, Is.EqualTo(whole).Within(whole * 0.001f));
                hot.SetBack();
                Assert.That(hot.Melted, Is.Zero);
                Assert.That(hot.Mesh.bounds.size.x, Is.EqualTo(1f).Within(1e-4f), "put back, it is whole again");
                Assert.That(hot.TryGetPoolBounds(out _), Is.False);
            }
        }

        [Test]
        public void AColumnStandsUntilItsFootIsEatenThenFallsToTheBurntSide()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Cube("Ground", Vector3.down * 0.5f, new Vector3(100f, 1f, 100f));
            foreach (float side in new[] { -1f, 1f })
            {
                var one = Cube("Column", Vector3.up * 1.5f, new Vector3(0.5f, 3f, 0.5f)).AddComponent<MeltableObject>();
                one.drops = 1500;
                Physics.SyncTransforms();
                Assert.That(HotMesh.TryMake(one, out var hot), Is.True);
                using (hot)
                {
                    one.Hold(hot.Lattice, one.gameObject.scene.GetPhysicsScene());
                    // (In its own space at real size it reaches from -1.5 to 1.5.)
                    var burner = new Vector3(side * 0.7f, 0.7f, 0f);
                    for (int i = 0; i < 40 && hot.Melted < 0.05f; i++) Burn(one, hot, burner, 1.5f, 0.25f);
                    Assert.That(hot.Melted, Is.GreaterThan(0.05f));
                    Assert.That(Mathf.Abs(hot.Mesh.bounds.center.x), Is.LessThan(0.2f), "red-hot through, it does not buckle under its own weight");
                    Assert.That(hot.Mesh.bounds.max.y, Is.GreaterThan(0.47f));
                    for (int i = 0; i < 60 && hot.Mesh.bounds.max.y > 0f; i++) Burn(one, hot, burner, 1.5f, 0.25f);
                    Assert.That(hot.Mesh.bounds.max.y, Is.LessThan(0f), "then it falls");
                    Assert.That(hot.Mesh.bounds.center.x * side, Is.GreaterThan(0.5f), "to the side that was eaten");
                }
                Object.DestroyImmediate(one.gameObject);
            }
        }

        [Test]
        public void TheSameHeatMeltsItTheSameWay()
        {
            var one = Block();
            var sums = new List<int>();
            for (int round = 0; round < 2; round++)
            {
                Assert.That(HotMesh.TryMake(one, out var hot), Is.True);
                using (hot)
                {
                    one.Hold(hot.Lattice, one.gameObject.scene.GetPhysicsScene());
                    for (int again = 0; again < 2; again++)
                    {
                        Burn(one, hot, new Vector3(0.7f, 0.3f, 0.4f), 1.5f, 7f);
                        Assert.That(hot.Melted, Is.GreaterThan(0.03f));
                        sums.Add(Look(hot).sum);
                        hot.SetBack();
                    }
                }
            }
            Assert.That(sums, Is.All.EqualTo(sums[0]), "to the last bit, also once it was put back");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator HalfMoltenItBreaksAndWhatHasSetCarries()
        {
            Block().gameObject.SetActive(false);
            foreach (var (name, x) in new[] { ("Broken", 0f), ("Set", 8f) })
            {
                var go = Cube(name, new Vector3(x, 0.6f, 0f), Vector3.one * 1.2f);
                go.SetActive(false);
                var part = go.AddComponent<BreakableObject>();
                part.material = BreakableBuildingBaker.Preset("Steel");
                part.pieces = 8;
                part.holdTogether = false;
                var melts = go.AddComponent<MeltableObject>();
                melts.drops = 800;
                go.SetActive(true);
            }
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            foreach (string name in new[] { "Broken", "Set" })
            {
                var one = GameObject.Find(name).GetComponent<MeltableObject>();
                Vector3 at = one.transform.position + new Vector3(0.9f, 0.2f, 0f);
                for (int i = 0; i < 700 && one.Melted < 0.3f; i++) { RuptureHeat.At(at, 1.6f, 2600f, Time.fixedDeltaTime * 2f); yield return new WaitForFixedUpdate(); }
                Assert.That(one.Melted, Is.GreaterThan(0.29f), name);
                Assert.That(one.IsBent, Is.True);
                one.coolTime = 1f;
            }
            var broken = GameObject.Find("Broken").GetComponent<BreakableObject>();
            float share = broken.GetComponent<MeltableObject>().Melted;
            broken.Break(broken.transform.position, Vector3.zero);
            Assert.That(broken.IsBroken, Is.True);
            float left = 0f;
            foreach (var piece in broken.Pieces) left += MeshSlicer.Volume(piece.GetComponent<MeshFilter>().sharedMesh) * Mathf.Abs(piece.transform.lossyScale.x * piece.transform.lossyScale.y * piece.transform.lossyScale.z);
            Assert.That(left, Is.EqualTo(1.728f * (1f - share)).Within(0.15f), "only what was still solid breaks");
            for (int i = 0; i < 600; i++) yield return new WaitForFixedUpdate();
            Assert.That(broken.GetComponent<MeltableObject>().Melted, Is.EqualTo(share).Within(0.02f), "what had melted stays that");
            var set = GameObject.Find("Set").GetComponent<MeltableObject>();
            Assert.That(set.Hottest, Is.LessThan(40f));
            Assert.That(Physics.Raycast(new Vector3(8.95f, 2f, 0f), Vector3.down, out var hit, 5f), Is.True);
            Assert.That(hit.point.y, Is.InRange(0.02f, 0.6f), "one stands on what has set");
            Assert.That(MeltableObject.RestoreAll(), Is.EqualTo(2));
            broken.Restore();
            yield return new WaitForFixedUpdate();
            Assert.That(broken.IsBroken, Is.False);
            Assert.That(set.WorldBounds.size.x, Is.EqualTo(1.2f).Within(0.01f));
            Assert.That(Physics.Raycast(new Vector3(8.95f, 2f, 0f), Vector3.down, out hit, 5f) && hit.point.y < 0.001f, Is.True, "put back, the pool is gone");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TakenOffOrSwitchedOffWhileItIsHotItStaysInTheShapeItHas([Values("taken off", "switched off")] string how)
        {
            TestScene.WithGround();
            foreach (int side in new[] { -1, 1 }) TestScene.Cube($"Post {side}", new Vector3(side * 2.4f, 1f, 0f), new Vector3(0.4f, 2f, 0.4f));
            var bar = TestScene.Cube("Bar", Vector3.up * 2.1f, new Vector3(5f, 0.2f, 0.3f));
            bar.AddComponent<Rigidbody>().mass = 100f;
            bar.AddComponent<MeltableObject>();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Frames(30);
            var melts = GameObject.Find("Bar").GetComponent<MeltableObject>();
            bar = melts.gameObject;
            for (int i = 0; i < 600 && !(melts.IsBent && bar.GetComponent<Rigidbody>().isKinematic); i++)
            {
                melts.Heated(bar.transform.position, 3f, 1100f, Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            yield return TestScene.Steps(60);
            var bent = bar.GetComponent<MeshFilter>().sharedMesh;
            float deep = bent.bounds.size.y;
            Assert.That(melts.IsBent, Is.True);
            if (how == "switched off") melts.enabled = false;
            else Object.Destroy(melts);
            yield return TestScene.Frames(5);
            Assert.That((bool)bar.GetComponent<MeshFilter>().sharedMesh, Is.True, "it is still there to be seen");
            Assert.That(bar.GetComponent<MeshFilter>().sharedMesh.bounds.size.y, Is.EqualTo(deep).Within(1e-4f), "as bent as it was");
            Assert.That(bar.GetComponent<Rigidbody>().isKinematic, Is.False, "and a body again");
            Assert.That(bar.GetComponents<Collider>().Any(c => c.enabled && c is not MeshCollider { sharedMesh: null }), Is.True, "that can be struck");
            Object.Destroy(bar);
            yield return TestScene.Frames(3);
            Assert.That((bool)bent, Is.False, "its meshes go with it");
            yield return new ExitPlayMode();
        }

        // What is left of something can be a sheet that lies aslant: its box is wide every way, but there is no block to be made of it.
        [Test]
        public void ASheetIsNoBlock()
        {
            var turn = Quaternion.Euler(35f, 20f, 50f);
            var sheet = new Vector3[25]; var slab = new Vector3[25];
            for (int i = 0; i < 25; i++)
            {
                sheet[i] = turn * new Vector3(i % 5, 0f, i / 5) * 0.2f;
                slab[i] = sheet[i] + turn * Vector3.up * (i % 2 * 0.1f);
            }
            Assert.Less(MeltableObject.DepthOf(sheet, Vector3.one), 1e-3f);
            Assert.AreEqual(0.1f, MeltableObject.DepthOf(slab, Vector3.one), 0.03f);
            Assert.AreEqual(0f, MeltableObject.DepthOf(new Vector3[4], Vector3.one));
        }
    }
}
