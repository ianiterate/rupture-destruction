using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Slicing while the game runs, breaking only inside a box, and skinned pieces on their bones.</summary>
    public class SliceAndRegionTests
    {
        [UnityTest]
        public IEnumerator ASliceCutsItInTwoAndThePartsCanBeCutAgain()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero);
            IReadOnlyList<BreakableObject> told = null;
            cube.Sliced += (_, p) => told = p;
            var parts = cube.Slice(new Plane(Vector3.up, new Vector3(0f, 0.25f, 0f)));
            Assert.That(parts.Count, Is.EqualTo(2));
            Assert.That(told, Is.EqualTo(parts));
            Assert.That(cube.IsBroken);
            Assert.That(parts[0].Volume + parts[1].Volume, Is.EqualTo(1f).Within(1e-3f), "the parts add up to it");
            Assert.That(Mathf.Min(parts[0].Volume, parts[1].Volume), Is.EqualTo(0.25f).Within(1e-3f), "cut where the plane was");
            foreach (var p in parts) Assert.That(p.GetComponent<Rigidbody>().mass, Is.EqualTo(p.Mass).Within(p.Mass * 0.01f));
            var again = parts[0].Slice(new Plane(Vector3.right, Vector3.zero));
            Assert.That(again.Count, Is.EqualTo(2), "a part is sliced like the whole");
            Assert.That(cube.Slice(new Plane(Vector3.up, Vector3.zero)).Count, Is.Zero, "what is cut is not cut twice");
            var missed = TestScene.Breakable(new Vector3(20f, 0f, 0f));
            Assert.That(missed.Slice(new Plane(Vector3.up, new Vector3(0f, 9f, 0f))).Count, Is.Zero, "a plane that misses cuts nothing");
            cube.Restore();
            yield return null;
            Assert.That(cube.IsBroken, Is.False);
            Assert.That(parts[0] == null && parts[1] == null && again[0] == null, "restored, the parts are gone");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABladeCutsWhatItPassesThrough()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero);
            var blade = new GameObject("Blade").AddComponent<RuptureBlade>();
            blade.planeAxis = BladeAxis.Y;
            IReadOnlyList<BreakableObject> parts = null;
            cube.Sliced += (_, p) => parts = p;
            Assert.That(blade.Cut(cube));
            Assert.That(parts.Count, Is.EqualTo(2));
            Assert.That(blade.Cuts, Is.EqualTo(1));
            Assert.That(blade.Cut(parts[0]), Is.False, "not again within its cooldown");

            // Moving: a thin trigger swept through a cube cuts it on the way.
            var target = TestScene.Breakable(new Vector3(10f, 0f, 0f));
            var moving = new GameObject("Moving blade");
            moving.transform.position = new Vector3(10f, 0.1f, -3f);
            var box = moving.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(2f, 0.02f, 0.5f);
            var body = moving.AddComponent<Rigidbody>();
            body.useGravity = false;
            var sweep = moving.AddComponent<RuptureBlade>();
            sweep.planeAxis = BladeAxis.Y; sweep.pushApart = 0f;
            IReadOnlyList<BreakableObject> cut = null;
            target.Sliced += (_, p) => cut = p;
            int told = 0;
            sweep.CutMade += (_, _) => told++;
            body.linearVelocity = Vector3.forward * 4f;
            float until = Time.time + 2f;
            while (cut == null && Time.time < until) yield return null;
            Assert.That(cut, Is.Not.Null, "the blade met it");
            Assert.That(target.IsBroken);
            Assert.That(told, Is.EqualTo(1));
            Assert.That(cut.Count, Is.EqualTo(2));
            Assert.That(Mathf.Min(cut[0].Volume, cut[1].Volume), Is.EqualTo(0.4f).Within(0.01f), "cut at the blade's height");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OnlyTheRegionBreaks()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.localScale = new Vector3(2f, 1f, 1f);
            cube.SetActive(false);
            var b = cube.AddComponent<BreakableObject>();
            b.pieces = 10; b.holdTogether = false; b.cutAhead = false;
            // The right-hand half, in the cube's own space.
            b.useBreakRegion = true;
            b.breakRegion = new Bounds(new Vector3(0.25f, 0f, 0f), new Vector3(0.5f, 1f, 1f));
            cube.SetActive(true);
            b.Break(Vector3.zero, Vector3.zero);
            float heaviest = 0f, mass = 0f;
            int left = 0;
            foreach (var p in b.Pieces)
            {
                heaviest = Mathf.Max(heaviest, p.mass); mass += p.mass;
                if (p.GetComponent<Renderer>().bounds.center.x < 0f) left++;
            }
            Assert.That(mass, Is.EqualTo(b.Mass).Within(b.Mass * 0.02f));
            Assert.That(heaviest, Is.EqualTo(b.Mass * 0.5f).Within(b.Mass * 0.02f), "the half outside the box stays one piece");
            Assert.That(left, Is.EqualTo(1));
            Assert.That(b.Pieces.Count, Is.InRange(6, 16), "the half inside is in pieces");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SkinnedPiecesStayOnTheirBones()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var b = TestScene.Post(out var lower, out var upper, false, one => { one.pieces = 12; one.holdTogether = true; one.followBones = true; });
            yield return null;
            // A blow too weak to free a piece: it is in pieces, all still held.
            b.Break(new Vector3(0f, 1f, 0f), Vector3.zero, 1f);
            Assert.That(b.IsBroken);
            Assert.That(b.Pieces.Count, Is.Zero);
            int onLower = lower.GetComponentsInChildren<RupturePiece>().Length, onUpper = upper.GetComponentsInChildren<RupturePiece>().Length;
            Assert.That(onLower, Is.GreaterThan(0));
            Assert.That(onUpper, Is.GreaterThan(0));
            Assert.That(onLower + onUpper, Is.GreaterThanOrEqualTo(8), "every piece is on a bone");
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(new Vector3(-5f, 0.5f, 0f), Vector3.right, out var met, 10f) && met.collider.GetComponent<RupturePiece>(), "and can be struck there");
            var top = upper.GetComponentInChildren<RupturePiece>().transform;
            Vector3 was = top.position;
            upper.position += Vector3.right * 2f;
            Assert.That((top.position - was - Vector3.right * 2f).magnitude, Is.LessThan(1e-3f), "and moves with it");
            Assert.That(b.Strike(top.GetComponent<Renderer>().bounds.center, Vector3.zero, b.BreakEnergy), "until a blow frees it");
            Assert.That(b.Pieces.Count, Is.GreaterThan(0));
            yield return new ExitPlayMode();
        }
    }
}
