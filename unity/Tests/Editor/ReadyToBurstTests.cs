using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// Ready To Burst: the pieces of an object that does not hold together wait as sleeping bodies. Until the blow nothing is different, and the blow
    /// does just what it does without it, with nothing left to put up.
    /// </summary>
    public class ReadyToBurstTests
    {
        const int Pieces = 40;

        static RuptureManager Manager(bool ready)
        {
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            manager.readyToBurst = ready;
            return manager;
        }

        static BreakableObject Block(Vector3 at, Transform under = null)
        {
            var go = TestScene.Cube("Block", at, new Vector3(1f, 2f, 0.5f));
            go.SetActive(false);
            go.transform.SetParent(under, false);
            go.transform.rotation = Quaternion.Euler(10f, 30f, 0f);
            var block = go.AddComponent<BreakableObject>();
            block.holdTogether = false;
            block.pieces = Pieces;
            block.seed = 7;
            go.SetActive(true);
            return block;
        }

        static IEnumerator Stood(BreakableObject block)
        {
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !(block.IsReady && block.Ahead.All);) yield return null;
            Assert.That(block.Ahead.All, "its pieces are made");
        }

        static List<Rigidbody> Waiting() => Object.FindObjectsByType<Rigidbody>().Where(b => ReadyPieces.Waits(b.transform)).ToList();

        static string Told(Rigidbody b) =>
            $"{b.name} layer {b.gameObject.layer} {b.mass:0.000} kg at {b.transform.position:F3} {b.position:F3} turned {b.transform.rotation:F3} size {b.transform.lossyScale:F3} " +
            $"goes {b.linearVelocity:F2} spins {b.angularVelocity:F2} {b.interpolation} under {(b.transform.parent ? b.transform.parent.name : "nothing")} drawn {b.GetComponent<MeshRenderer>().enabled}";

        [UnityTest]
        public IEnumerator TheBlowDoesTheSameAndPutsNothingUp([Values(false, true)] bool underAnother)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = Manager(false);
            var told = new List<List<string>>();
            foreach (bool ready in new[] { false, true })
            {
                manager.readyToBurst = ready;
                Transform under = null;
                if (underAnother)
                {
                    under = new GameObject("Group").transform;
                    under.position = new Vector3(3f, 0f, 1f);
                    under.localScale = Vector3.one * 2f;
                }

                var block = Block(Vector3.up * 3f, under);
                yield return Stood(block);
                Assert.That(Waiting().Count, Is.EqualTo(ready ? block.Ahead.Count : 0));
                // (It can have been moved since.)
                block.transform.position += Vector3.right;
                var before = new HashSet<Collider>(Object.FindObjectsByType<Collider>());
                Assert.That(block.Strike(block.transform.position, new Vector3(6f, 1f, 0f), block.BreakEnergy * 2f), "it breaks");
                int added = Object.FindObjectsByType<Collider>().Count(c => !before.Contains(c));
                Assert.That(added, Is.EqualTo(ready ? 0 : block.Pieces.Count), "colliders put up in the frame of the blow");
                Assert.That(Waiting(), Is.Empty);
                told.Add(block.Pieces.Select(Told).ToList());
                Assert.That(block.Pieces.All(b => b.gameObject.hideFlags == HideFlags.None), "they are in the Hierarchy");
                // Seen where it stood from the first frame on, not on its way from where it waited.
                for (int i = 0; i < 10; i++)
                {
                    yield return null;
                    Assert.That(block.Pieces.Max(b => b.transform.position.y), Is.LessThan(20f));
                }

                foreach (var body in block.Pieces) Object.Destroy(body.gameObject);
                Object.Destroy(block.gameObject);
                yield return null;
            }

            Assert.That(told[1], Is.EqualTo(told[0]));
            yield return new ExitPlayMode();
        }

        // (The manual says so: also without a manager, and in scenes made before there was the setting.)
        [UnityTest]
        public IEnumerator ItIsOnUnlessTurnedOff([Values(false, true)] bool hasManager)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            if (hasManager) new GameObject("Manager").AddComponent<RuptureManager>();
            var block = Block(Vector3.up);
            yield return Stood(block);
            Assert.That(Waiting().Count, Is.EqualTo(block.Ahead.Count).And.GreaterThan(0));
            Assert.That(Waiting().All(b => b.position.y > 9000f), "as the manual tells how to leave them out");
            yield return new ExitPlayMode();
        }

        // Also of two objects in the same place, as they come from a pool: their bodies do not touch, or they would wake and fall.
        [UnityTest]
        public IEnumerator WhatWaitsSleepsOutOfReachAndIsNotDrawn()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager(true);
            var blocks = new[] { Block(Vector3.up), Block(Vector3.up) };
            foreach (var block in blocks) yield return Stood(block);
            for (float since = Time.time; Time.time - since < 1f;) yield return null;
            var waiting = Waiting();
            Assert.That(waiting.Count, Is.EqualTo(blocks.Sum(b => b.Ahead.Count)).And.GreaterThan(Pieces));
            Assert.That(waiting.All(b => b.IsSleeping()), "they sleep");
            Assert.That(waiting.Min(b => b.position.y), Is.GreaterThan(9000f));
            Assert.That(waiting.All(b => !b.GetComponent<MeshRenderer>().enabled), "nothing of them is drawn");
            Assert.That(Physics.OverlapSphereNonAlloc(Vector3.zero, 1000f, new Collider[10]), Is.EqualTo(2), "only the two objects are there");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator TheyGoWithTheirObjectAndOneThatIsLostIsNoHarm()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager(true);
            var gone = Block(Vector3.up);
            yield return Stood(gone);
            Object.Destroy(gone.gameObject);
            yield return null;
            yield return null;
            Assert.That(Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include), Is.Empty);

            var block = Block(Vector3.up);
            yield return Stood(block);
            int count = block.Ahead.Count;
            Object.Destroy(Waiting()[3].gameObject);
            yield return null;
            Assert.That(block.Strike(block.transform.position, Vector3.right * 6f, block.BreakEnergy * 2f), "it breaks");
            Assert.That(block.Pieces.Count(b => b), Is.EqualTo(count));
            yield return null;
            Assert.That(Object.FindObjectsByType<Rigidbody>().Length, Is.EqualTo(count), "and nothing stays behind");
            yield return new ExitPlayMode();
        }

        // Where every round has to be the same, what waits would be part of the physics: there they wait switched off, as ever.
        [UnityTest]
        public IEnumerator NotInAWorldThatRepeats()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager(true);
            new GameObject("World").AddComponent<RuptureWorld>();
            var block = Block(Vector3.up);
            yield return Stood(block);
            Assert.That(Waiting(), Is.Empty);
            yield return new ExitPlayMode();
        }
    }
}
