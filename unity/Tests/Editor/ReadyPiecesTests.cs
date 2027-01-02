using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Pieces that are made before anything strikes the object, and wait switched off.</summary>
    public class ReadyPiecesTests
    {
        const int Pieces = 30;

        static IEnumerator Made(BreakableObject one, int wanted = Pieces)
        {
            for (int i = 0; i < 600 && (!one.IsReady || one.Ahead.Count < wanted); i++) yield return null;
            Assert.That(one.IsReady && one.Ahead.Count >= wanted, $"{one.Ahead.Count} of {wanted} pieces wait");
        }

        // All that can be seen of the pieces it broke into, and of those that still hold.
        static List<string> Told(BreakableObject one)
        {
            var told = Loose(one);
            for (int i = 0; one.Held.objects != null && i < one.Held.objects.Length; i++)
            {
                var piece = one.Held.objects[i];
                var above = piece.transform.parent;
                told.Add($"{piece.name} {one.Held.Holds(i)} {(piece.transform.position - one.transform.position):F3} {piece.transform.eulerAngles:F1} {piece.transform.lossyScale:F3} {piece.activeInHierarchy} {piece.layer} {(above ? above.name : "none")} {piece.scene.name}");
            }

            return told;
        }

        static List<string> Loose(BreakableObject one) => one.Pieces.Select(p =>
        {
            Vector3 at = p.transform.position - one.transform.position;
            var drawn = p.GetComponent<MeshRenderer>();
            string scene = p.gameObject.scene.name, above = p.transform.parent ? p.transform.parent.name : "none";
            return $"{p.name} {p.mass:F3} {at:F3} {p.transform.lossyScale:F3} {p.transform.eulerAngles:F1} {p.linearVelocity:F3} {p.angularVelocity:F3} {p.gameObject.layer} {p.gameObject.activeInHierarchy} {p.interpolation} "
                + $"{p.GetComponent<MeshCollider>().sharedMesh.vertexCount} {p.GetComponent<MeshFilter>().sharedMesh.vertexCount} {string.Join(",", drawn.sharedMaterials.Select(m => m ? m.name : "none"))} {drawn.shadowCastingMode} {scene} {above}";
        }).ToList();

        [UnityTest]
        public IEnumerator PiecesMadeAheadAreTheSameAsThoseMadeInTheBlow()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            yield return null;
            var parent = new GameObject("Parent").transform;
            parent.SetPositionAndRotation(new Vector3(3f, 2f, 1f), Quaternion.Euler(0f, 30f, 0f));
            parent.localScale = Vector3.one * 2f;
            foreach (var (above, held) in new[] { (null, false), (parent, false), (null, true), (parent, true) })
            {
                var told = new List<List<string>>();
                foreach (int most in new[] { 0, 3000 })
                {
                    manager.piecesAhead = most;
                    var cube = TestScene.Breakable(Vector3.up * 5f, Pieces, true);
                    cube.holdTogether = held;
                    if (above) cube.transform.SetParent(above, false);
                    yield return Made(cube, most > 0 ? Pieces : 0);
                    Assert.That(cube.Ahead.Count, Is.EqualTo(most > 0 ? Pieces : 0));
                    if (above) Assert.That(above.childCount, Is.EqualTo(1), "what waits does not show under the object's parent");
                    Assert.That(Object.FindObjectsByType<Rigidbody>().All(b => b.IsSleeping() && b.position.y > 9000f), "and is no part of what happens in the scene");
                    // (It may be somewhere else by the time it breaks.)
                    cube.transform.position += Vector3.right * 4f;
                    cube.Break(cube.transform.position + Vector3.up * 0.5f, Vector3.down * 3f, held ? cube.BreakEnergy * 0.5f : 0f);
                    told.Add(Told(cube));
                    Assert.That(ReadyPieces.Waiting, Is.Zero, "none waits any more");
                    Object.DestroyImmediate(cube.gameObject);
                    foreach (var piece in Object.FindObjectsByType<MeshCollider>()) if (piece) Object.DestroyImmediate(piece.transform.parent && piece.transform.parent != above ? piece.transform.parent.gameObject : piece.gameObject);
                }

                Assert.That(told[0].Count, Is.GreaterThan(held ? 3 : Pieces / 2));
                Assert.That(told[1], Is.EqualTo(told[0]));
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator NoMoreWaitThanTheLimitAllows()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            manager.piecesAhead = Pieces + 5;
            yield return null;
            BreakableObject first = TestScene.Breakable(Vector3.zero, Pieces, true), second = TestScene.Breakable(Vector3.right * 3f, Pieces, true);
            yield return TestScene.Seconds(1f);
            Assert.That(first.Ahead.Count + second.Ahead.Count, Is.EqualTo(ReadyPieces.Waiting).And.InRange(1, Pieces + 5));
            BreakableObject has = first.Ahead.Count > 0 ? first : second, waits = has == first ? second : first;
            Assert.That(waits.Ahead.Count, Is.Zero);
            // The place goes to the other once it is free, and comes back with the object.
            has.gameObject.SetActive(false);
            yield return TestScene.Seconds(0.5f);
            Assert.That(has.Ahead.Count, Is.Zero, "one that is switched off keeps none");
            Assert.That(waits.Ahead.Count, Is.GreaterThan(0));
            waits.Break(waits.transform.position, Vector3.zero);
            Assert.That(ReadyPieces.Waiting, Is.Zero);
            waits.Restore();
            yield return TestScene.Seconds(0.5f);
            Assert.That(waits.Ahead.Count, Is.GreaterThan(0), "one that is put back has them made again");
            waits.holdTogether = true;
            waits.Break(waits.transform.position, Vector3.zero, waits.BreakEnergy);
            Assert.That(ReadyPieces.Waiting, Is.Zero, "those of another kind are thrown away");
            Assert.That(waits.Held.objects.Length, Is.GreaterThan(Pieces / 2));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatChangedSinceIsSeenOnThePieces()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero, Pieces, true);
            yield return Made(cube);
            var painted = new Material(cube.GetComponent<MeshRenderer>().sharedMaterial) { name = "Painted" };
            cube.GetComponent<MeshRenderer>().sharedMaterial = painted;
            cube.name = "Renamed";
            cube.Break(Vector3.zero, Vector3.zero);
            Assert.That(cube.Pieces.Count, Is.GreaterThan(Pieces / 2));
            Assert.That(cube.Pieces.Any(p => p.GetComponent<MeshRenderer>().sharedMaterials.Contains(painted)), "they wear what it wore when it broke");
            yield return new ExitPlayMode();
        }
    }
}
