using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Cutting with a shape, and an animated mesh cut ahead in its rest pose.</summary>
    public class ShapeAndSkinTests
    {
        static IEnumerator Seconds(float seconds)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < until) yield return null;
        }

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        // A wall 4 m wide, 3 m high and 0.4 m thick, standing on the ground plane.
        static BreakableObject Wall()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.position = new Vector3(0f, 1.5f, 0f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.4f);
            wall.SetActive(false);
            var b = wall.AddComponent<BreakableObject>();
            b.pieces = 20; b.holdTogether = false; b.cutAhead = false;
            wall.SetActive(true);
            return b;
        }

        // A cylinder 1 m across lying through the wall, 1.5 m up.
        static RuptureCutter Drill(ShapeCut mode)
        {
            var drill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(drill.GetComponent<Collider>());
            drill.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, 0f), Quaternion.Euler(90f, 0f, 0f));
            var cutter = drill.AddComponent<RuptureCutter>();
            cutter.mode = mode;
            return cutter;
        }

        static float MassOf(IEnumerable<BreakableObject> parts)
        {
            float mass = 0f;
            foreach (var p in parts) mass += p.GetComponent<Rigidbody>().mass;
            return mass;
        }

        [Test]
        public void ABoxCutOutOfABoxLeavesTheRestClosed()
        {
            var block = MeshSlicer.Box(Vector3.zero, Vector3.one * 2f);
            var planes = MeshSlicer.HullPlanes(Primitive(PrimitiveType.Cube), Matrix4x4.Translate(new Vector3(1f, 1f, 1f)));
            Assert.AreEqual(6, planes.Count, "a cube has six faces");
            Assert.IsTrue(MeshSlicer.Carve(block, planes, out var inside, out var outside, out var blocks));
            // The unit cube round the block's corner takes an eighth of a cubic metre out of it.
            Assert.AreEqual(0.125f, MeshSlicer.Volume(inside), 1e-3f);
            Assert.AreEqual(8f - 0.125f, MeshSlicer.Volume(outside), 1e-3f);
            Assert.IsFalse(MeshSlicer.IsOpen(outside), "what is left is a closed solid");
            float sum = 0f;
            foreach (var b in blocks) sum += MeshSlicer.Volume(b);
            Assert.AreEqual(8f - 0.125f, sum, 1e-3f, "and its blocks are all of it");
        }

        [Test]
        public void AShapeThatMissesCutsNothing()
        {
            var block = MeshSlicer.Box(Vector3.zero, Vector3.one);
            var cube = Primitive(PrimitiveType.Cube);
            Assert.IsFalse(MeshSlicer.Carve(block, MeshSlicer.HullPlanes(cube, Matrix4x4.Translate(Vector3.right * 5f)), out var inside, out var outside, out _));
            Assert.IsTrue(inside.Empty);
            Assert.AreSame(block, outside);
            Assert.IsFalse(MeshSlicer.Carve(block, MeshSlicer.HullPlanes(cube, Matrix4x4.Scale(Vector3.one * 3f)), out inside, out outside, out _));
            Assert.AreSame(block, inside, "all of it lies inside a shape that is larger");
            Assert.IsTrue(outside.Empty);
        }

        [Test]
        public void ACylinderIsCutAsItsSidesAndEnds()
        {
            var planes = MeshSlicer.HullPlanes(Primitive(PrimitiveType.Cylinder), Matrix4x4.identity);
            Assert.That(planes.Count, Is.InRange(22, 26), "twenty sides and two ends, and the box round it");
            foreach (var p in planes) Assert.That(p.GetDistanceToPoint(Vector3.zero), Is.LessThan(0f), "every plane faces out");
        }

        [UnityTest]
        public IEnumerator ACutterCarvesAHoleThroughAWall()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = Wall();
            var cutter = Drill(ShapeCut.Carve);
            IReadOnlyList<BreakableObject> told = null;
            wall.Sliced += (_, p) => told = p;
            yield return null;
            float whole = wall.Mass;
            Assert.AreEqual(1, cutter.Cut());
            Assert.That(wall.IsBroken);
            Assert.AreEqual(1, told.Count, "the wall round the hole is one part");
            // A twenty-sided hole 1 m across through 0.4 m of concrete.
            float hole = 0.5f * 20f * 0.25f * Mathf.Sin(Mathf.PI / 10f) * 0.4f * 2400f;
            Assert.AreEqual(whole - hole, MassOf(told), whole * 0.01f);
            Assert.That(told[0].GetComponents<MeshCollider>().Length, Is.GreaterThan(3), "it collides as several convex blocks");
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1.5f, -5f), Vector3.forward, 10f), "a ray through the hole meets nothing");
            Assert.IsTrue(Physics.Raycast(new Vector3(1.5f, 1.5f, -5f), Vector3.forward, 10f), "one beside it meets the wall");
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 2.6f, -5f), Vector3.forward, 10f), "and one above it");
            // What is left can be sliced and broken like anything else.
            var halves = told[0].Slice(new Plane(Vector3.right, new Vector3(1.2f, 0f, 0f)));
            Assert.AreEqual(2, halves.Count);
            Assert.AreEqual(whole - hole, MassOf(halves), whole * 0.01f);
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1.5f, -5f), Vector3.forward, 10f), "the hole is still open in the half that has it");
            Assert.IsTrue(Physics.Raycast(new Vector3(-1.5f, 1.5f, -5f), Vector3.forward, 10f));
            // A second hole beside the first leaves both open.
            var drill = cutter.transform;
            drill.position = new Vector3(-1.2f, 1.5f, 0f);
            Assert.AreEqual(1, cutter.Cut());
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1.5f, -5f), Vector3.forward, 10f), "the first hole");
            Assert.IsFalse(Physics.Raycast(new Vector3(-1.2f, 1.5f, -5f), Vector3.forward, 10f), "and the second");
            Assert.IsTrue(Physics.Raycast(new Vector3(-0.6f, 2.6f, -5f), Vector3.forward, 10f), "with wall between and above them");
            halves = new List<BreakableObject>(Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Exclude)).FindAll(b => !b.IsBroken);
            Assert.AreEqual(2, halves.Count);
            halves[0].Break(halves[0].transform.position, Vector3.zero);
            Assert.That(halves[0].Pieces.Count, Is.GreaterThan(3));
            wall.Restore();
            yield return null;
            Assert.IsFalse(wall.IsBroken);
            Assert.AreEqual(1, Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Exclude).Length, "restored: only the wall is left");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SplitKeepsBothSidesAndKeepOnlyTheInside()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var wall = Wall();
            var cutter = Drill(ShapeCut.Split);
            yield return null;
            float whole = wall.Mass;
            var parts = cutter.Cut(wall);
            Assert.AreEqual(2, parts.Count, "the plug and the wall round it");
            Assert.AreEqual(whole, MassOf(parts), whole * 0.01f);
            wall.Restore();
            cutter.mode = ShapeCut.Keep;
            yield return null;
            parts = cutter.Cut(wall);
            Assert.AreEqual(1, parts.Count, "only the plug");
            Assert.That(MassOf(parts), Is.LessThan(whole * 0.1f));
            wall.Restore();
            // Off the frame: the parts come a moment later.
            cutter.mode = ShapeCut.Carve; cutter.offTheFrame = true;
            yield return null;
            Assert.AreEqual(1, cutter.Cut());
            Assert.IsFalse(wall.IsBroken, "not yet");
            yield return Seconds(1f);
            Assert.IsTrue(wall.IsBroken);
            yield return new ExitPlayMode();
        }

        static BreakableObject Post(out Transform upper, SkinnedCut cut) =>
            TestScene.Post(out _, out upper, false, one => { one.pieces = 24; one.holdTogether = false; one.skinnedCut = cut; });

        [UnityTest]
        public IEnumerator AnAnimatedMeshCutAheadBreaksWhereItsBonesAre()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Physics.gravity = Vector3.zero;
            var post = Post(out var upper, SkinnedCut.Ahead);
            Assert.IsTrue(post.CutInRestPose);
            yield return Seconds(0.5f);   // cut in the background, as it would be while its animation plays
            // The upper bone is carried 2 m to the side and goes on moving at 3 m/s.
            upper.position += Vector3.right * 2f;
            Time.captureFramerate = 50;   // even frames, so the speed asked for is the speed moved at
            for (int i = 0; i < 6; i++) { upper.position += Vector3.right * (3f / 50f); yield return null; }
            Time.captureFramerate = 0;
            float at = upper.position.x;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            post.Break(new Vector3(0f, -5f, 0f), Vector3.zero);
            watch.Stop();
            Debug.Log($"SKIN a cut-ahead animated mesh of {post.Pieces.Count} pieces broke in {watch.Elapsed.TotalMilliseconds:0.00} ms");
            Assert.That(post.IsBroken);
            float mass = 0f, moved = 0f; Vector3 carried = Vector3.zero; int n = 0;
            foreach (var p in post.Pieces)
            {
                mass += p.mass;
                float x = p.GetComponent<Renderer>().bounds.center.x;
                if (x < 1f) { Assert.That(Mathf.Abs(x), Is.LessThan(0.25f), "the lower half stays where its bone is"); continue; }
                Assert.That(Mathf.Abs(x - at), Is.LessThan(0.3f), "the upper half is where its bone has gone");
                moved += p.mass; carried += p.linearVelocity; n++;
            }
            Assert.AreEqual(0.4f * 0.4f * 2f * 2400f, mass, 0.32f * 2400f * 0.03f, "all of the post, at its real size");
            Assert.AreEqual(0.5f, moved / mass, 0.15f, "about half of it went with the upper bone");
            Assert.AreEqual(3f, (carried / n).x, 1.2f, "and flies on with the bone's own speed");
            // Put back, it breaks again from the same cut.
            post.Restore();
            Assert.IsFalse(post.IsBroken);
            post.Break(Vector3.zero, Vector3.zero);
            Assert.That(post.Pieces.Count, Is.GreaterThan(10));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatABlowCutsOffFromTheRootBoneFalls()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // The upper bone hangs from the lower one, which is the skeleton's root.
            var b = TestScene.Post(out var lower, out var upper, true, one => { one.pieces = 24; one.holdTogether = true; one.followBones = true; });
            yield return Seconds(0.5f);
            // A blow too weak to free a piece: it is in pieces, every one riding its bone.
            b.Break(new Vector3(0f, 5f, 0f), Vector3.zero, 1f);
            Assert.That(b.Pieces.Count, Is.Zero);
            int onUpper = upper.GetComponentsInChildren<RupturePiece>().Length;
            var onLower = new List<RupturePiece>();
            foreach (var piece in lower.GetComponentsInChildren<RupturePiece>()) if (piece.transform.parent == lower) onLower.Add(piece);
            Assert.That(onLower.Count, Is.GreaterThan(3));
            Assert.That(onUpper, Is.GreaterThan(3));
            // Every piece on the root bone is knocked out: nothing holds the upper half any more.
            foreach (var piece in onLower) if (piece) b.Strike(piece.GetComponent<Renderer>().bounds.center, Vector3.zero, b.BreakEnergy);
            int left = 0;
            foreach (var piece in upper.GetComponentsInChildren<RupturePiece>()) if (piece.transform.parent == upper) left++;
            Assert.That(left, Is.Zero, "what the root bone no longer holds leaves its bone and falls");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AnAnimatedMeshCanStillBeCutInTheExactPose()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var post = Post(out var upper, SkinnedCut.InPose);
            Assert.IsFalse(post.CutInRestPose);
            yield return null;
            upper.position += Vector3.right * 2f;
            yield return null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            post.Break(Vector3.zero, Vector3.zero);
            watch.Stop();
            Debug.Log($"SKIN the same mesh cut in its pose at the blow broke in {watch.Elapsed.TotalMilliseconds:0.00} ms");
            Assert.That(post.IsBroken);
            float mass = 0f;
            foreach (var p in post.Pieces) mass += p.mass;
            Assert.That(mass, Is.GreaterThan(0.32f * 2400f * 0.9f), "the stretched pose is cut as it stands");
            yield return new ExitPlayMode();
        }

        [Test]
        public void AnAnimatedMeshsCutCanBeSaved()
        {
            TestScene.Empty();
            var post = Post(out _, SkinnedCut.Ahead);
            const string path = "Assets/RuptureSkinCutTest.asset";
            try
            {
                var saved = BreakableObjectBaker.Bake(post, path);
                Assert.IsNotNull(saved);
                Assert.That(saved.Count, Is.GreaterThan(10));
                Assert.AreSame(saved, post.baked);
                Assert.IsTrue(BreakableObjectBaker.UpToDate(post));
                Assert.IsTrue(saved.Fits(post.GetComponent<SkinnedMeshRenderer>().sharedMesh, Vector3.one));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
