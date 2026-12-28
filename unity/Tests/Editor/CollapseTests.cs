using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A building brought down on command, and foundation boxes for buildings and for objects that hold together.</summary>
    public class CollapseTests : BakingTests
    {
        static void BakeSample(bool withFoundation)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            var building = SampleBuilding.Create(Vector3.zero);
            if (withFoundation)
            {
                // Everything from the first floor up is fixed.
                var box = new GameObject("Foundation").AddComponent<RuptureFoundation>();
                box.centre = new Vector3(0f, 13f, 0f); box.size = new Vector3(40f, 20f, 40f);
            }
            Bake(building);
        }

        /// <summary>What gives way as it falls throws its chips and its dust where it is by then, not where it stood.</summary>
        [UnityTest]
        public IEnumerator WhatGivesWayAsItFallsDoesSoWhereItIs()
        {
            BakeSample(false);
            yield return new EnterPlayMode();
            var player = Object.FindAnyObjectByType<BakedBuilding>();
            float top = player.WorldBounds.max.y, last = top;
            player.Broke += (_, at) => last = at.y;
            player.Collapse(1f, 2f);
            yield return new WaitWhile(() => player.Collapsing);
            Debug.Log($"SHAPE collapse: {top:0.0} m high, its roof gives way at {last:0.0} m");
            Assert.That(last, Is.LessThan(0.6f * top), "the roof gives way near the ground");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABuildingComesDownOnCommandAndByItselfOnceMostlyGone()
        {
            BakeSample(false);
            yield return new EnterPlayMode();
            var player = Object.FindAnyObjectByType<BakedBuilding>();
            int started = 0;
            player.CollapseStarted += _ => started++;
            Assert.That(player.Collapse(1f, 1f), Is.GreaterThan(10));
            Assert.That(player.Collapsing);
            Assert.That(started, Is.EqualTo(1));
            float early = player.StandingShare;
            yield return TestScene.Seconds(2.5f);
            Assert.That(player.Collapsing, Is.False);
            Debug.Log($"collapse: early {early:0.00} late {player.StandingShare:0.00}");
            Assert.That(early, Is.GreaterThan(0.9f), "it goes over time, not at once");
            Assert.That(player.StandingShare, Is.LessThan(0.15f), "all but what stands on the ground is down");

            Assert.That(BakedBuilding.RestoreAll(), Is.EqualTo(1));
            Assert.That(player.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            yield return TestScene.Seconds(0.5f);
            Assert.That(player.StandingShare, Is.EqualTo(1f).Within(1e-4f), "restored, its links hold again");

            // By itself: once any of it is gone, with the limit set just under whole.
            player.collapseBelow = 0.999f; player.collapseTime = 0.5f;
            player.Blast(new Vector3(0f, 1.5f, 0f), 2e6f);
            yield return TestScene.Seconds(3f);
            Assert.That(started, Is.EqualTo(2));
            Assert.That(player.StandingShare, Is.LessThan(0.15f));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABuildingThatTheGameMovesIsMetWhereItStandsThen()
        {
            BakeSample(false);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            var before = building.WorldBounds;
            building.transform.position += new Vector3(300f, 0f, 0f);
            Physics.SyncTransforms();
            Assert.That(building.WorldBounds.center.x, Is.EqualTo(before.center.x + 300f).Within(0.01f));
            RuptureBlast.At(new Vector3(before.center.x, 1.5f, before.min.z), 2e6f);
            Assert.That(building.StandingShare, Is.EqualTo(1f), "a blast where it stood does nothing to it");
            RuptureBlast.At(new Vector3(before.center.x + 300f, 1.5f, before.min.z), 2e6f);
            Assert.That(building.StandingShare, Is.LessThan(1f), "one where it stands now does");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ChunkSettingsChangeTheRubbleAndNothingElse()
        {
            BakeSample(false);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.debrisBelow = 1000f;   // everything the blow frees crumbles
            var bounds = building.WorldBounds;
            var at = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z);
            var found = new List<(int chunks, int standing)>();
            foreach (var (size, amount) in new[] { (1f, 1f), (3f, 1f), (1f, 0f), (1f, 2f) })
            {
                building.Restore();
                RuptureDebris.Clear();   // (restoring one building leaves the scene's debris lying)
                building.chunkSize = size; building.chunkAmount = amount;
                building.Break(at, 1.5f, Vector3.forward * 5f);
                found.Add((RuptureDebris.Active, building.StandingPieces));
            }
            Assert.That(found[0].chunks, Is.GreaterThan(10), "the blow throws rubble");
            Assert.That(found[1].chunks, Is.GreaterThan(0).And.LessThan(found[0].chunks), "big chunks are fewer");
            Assert.That(found[2].chunks, Is.Zero, "none are thrown when none are asked for");
            Assert.That(found[3].chunks, Is.EqualTo(found[0].chunks * 2).Within(2), "twice as many when asked");
            foreach (var (_, standing) in found) Assert.That(standing, Is.EqualTo(found[0].standing), "the blow itself is the same");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AWindowGoesToAsManyShardsInABigBreak()
        {
            const int panes = 12;
            TestScene.WithGround();
            var root = new GameObject("Windows");
            for (int i = 0; i < panes; i++)
            {
                var pane = TestScene.Part(root, "Pane " + i, new Vector3(((i % 4) - 1.5f) * 1.6f, 0.8f + (i / 4 * 1.6f), 0f), new Vector3(1.6f, 1.6f, 0.02f));
                pane.GetComponent<MeshRenderer>().sharedMaterial = BreakableBuildingBaker.PackageMaterial("Sample Glass");
                pane.AddComponent<BreakableElement>().cut = BreakableElement.CutMode.KeepWhole;
            }
            Bake(root, "Glass");
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.debrisBelow = 1000f; building.crunch = 0;   // every pane shatters, and nothing else is thrown
            foreach (int most in new[] { 100, panes - 1 })
            {
                building.Restore();
                RuptureDebris.Clear();
                building.debrisPerBreak = most;
                building.Break(new Vector3(0f, 2.4f, 0f), 5f, Vector3.forward * 3f);
                Assert.That(building.StandingPieces, Is.Zero);
                Assert.That(RuptureDebris.Active, Is.EqualTo(panes * 8), most < panes ? "with more loose at once than are thrown in full" : "in a small break");
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatAFoundationBoxHoldsStaysUp()
        {
            BakeSample(true);
            yield return new EnterPlayMode();
            var player = Object.FindAnyObjectByType<BakedBuilding>();
            player.Collapse(1f, 0f);
            yield return TestScene.Seconds(2f);
            Debug.Log($"collapse with foundation: {player.StandingShare:0.00}");
            Assert.That(player.StandingShare, Is.GreaterThan(0.6f), "the upper floors are foundation: with every link let go they still stand");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AFoundationBoxSaysWhichPiecesOfAnObjectAreFixed()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.transform.position = new Vector3(0f, 1.5f, 0f);
            pillar.transform.localScale = new Vector3(0.5f, 3f, 0.5f);
            pillar.SetActive(false);
            var b = pillar.AddComponent<BreakableObject>();
            b.pieces = 24; b.holdTogether = true; b.cutAhead = false;
            pillar.SetActive(true);
            // Fixed at its top, as if built into a ceiling.
            var box = new GameObject("Foundation").AddComponent<RuptureFoundation>();
            box.transform.position = new Vector3(0f, 2.8f, 0f);
            box.size = new Vector3(1f, 0.6f, 1f);
            // A blow through its middle.
            b.Break(new Vector3(0f, 1.5f, 0f), Vector3.zero, b.BreakEnergy * 0.3f);
            yield return null;
            Assert.That(b.Pieces.Count, Is.GreaterThan(0), "the blow freed some");
            int standing = 0;
            foreach (var piece in Object.FindObjectsByType<RupturePiece>(FindObjectsInactive.Exclude))
            {
                if (piece.GetComponentInParent<Rigidbody>() || !piece.TryGetComponent<Renderer>(out var r)) continue;
                standing++;
                Assert.That(r.bounds.center.y, Is.GreaterThan(1.3f), "what still stands hangs from the top; the bottom has let go");
            }
            Assert.That(standing, Is.GreaterThan(0));
            yield return new ExitPlayMode();
        }
    }
}
