using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Breaking an object while the game runs, with nothing baked.</summary>
    public class BreakableObjectTests
    {
        // Each test plays in an empty scene of its own, not in whatever scene was open before.
        [UnityTest]
        public IEnumerator BrokenIsRaisedWithTheFreedPiecesAlreadyInPieces()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            GameObject.CreatePrimitive(PrimitiveType.Plane);
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.transform.position = new Vector3(0f, 1.5f, 0f);
            pillar.transform.localScale = new Vector3(0.5f, 3f, 0.5f);
            var breakable = pillar.AddComponent<BreakableObject>();   // holds together, as it does unless told otherwise
            breakable.pieces = 30;
            int inHandler = -1;
            breakable.Broken += (b, at) => inHandler = b.Pieces.Count;
            yield return TestScene.Seconds(0.5f);
            breakable.Break(new Vector3(0f, 2.5f, -0.25f), Vector3.forward * 5f, breakable.BreakEnergy * 0.5f);
            Assert.That(breakable.IsBroken);
            Assert.That(inHandler, Is.GreaterThan(0), "a handler of Broken can read the pieces the blow freed");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ACubeBreaksIntoPiecesThatAddUpToIt()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.localScale = new Vector3(2f, 1f, 0.5f);
            var breakable = cube.AddComponent<BreakableObject>();
            breakable.pieces = 20;
            breakable.holdTogether = false;   // the whole of it
            Assert.That(breakable.Volume, Is.EqualTo(1f).Within(1e-3f));
            yield return TestScene.Seconds(0.5f);   // cut ahead in the background
            breakable.Break(cube.transform.position, Vector3.zero);
            Assert.That(breakable.IsBroken);
            Assert.That(breakable.Pieces.Count, Is.InRange(10, 30));
            float mass = 0f;
            foreach (var p in breakable.Pieces) mass += p.mass;
            Assert.That(mass, Is.EqualTo(breakable.Mass).Within(breakable.Mass * 0.02f), "the pieces weigh what the cube did");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EveryPieceIsCompleteAndNothingElseIsMade([Values] bool together)
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var parent = new GameObject("Parent").transform;
            parent.localScale = new Vector3(2f, 1f, 0.5f);
            var breakable = TestScene.Breakable(Vector3.up * 2f, 20);
            breakable.transform.SetParent(parent, true);
            breakable.gameObject.layer = 4;
            breakable.holdTogether = together;
            breakable.Break(breakable.transform.position, Vector3.zero, breakable.BreakEnergy);
            var pieces = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Where(f => f.gameObject != breakable.gameObject).ToArray();
            Assert.That(pieces.Length, Is.GreaterThan(5));
            if (!together) Assert.That(breakable.Pieces.Count, Is.EqualTo(pieces.Length));
            Assert.That(pieces.Select(p => p.sharedMesh).Distinct().Count(), Is.EqualTo(pieces.Length), "each has a mesh of its own");
            foreach (var piece in pieces)
            {
                Assert.That(piece.gameObject.activeInHierarchy, piece.name);
                Assert.That(piece.gameObject.layer, Is.EqualTo(4), piece.name);
                Assert.That(Vector3.Distance(piece.transform.lossyScale, Vector3.one), Is.LessThan(1e-4f), piece.name);
                var solid = piece.GetComponent<MeshCollider>();
                Assert.That(solid.convex && solid.sharedMesh && solid.sharedMesh.vertexCount > 3, piece.name);
                Assert.That(piece.GetComponent<MeshRenderer>().sharedMaterials, Is.All.Not.Null, piece.name);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator AFallingWeightBreaksItButALightTouchDoesNot()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            GameObject.CreatePrimitive(PrimitiveType.Plane);   // the ground
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.transform.position = new Vector3(0f, 0.5f, 0f);
            var breakable = crate.AddComponent<BreakableObject>();
            breakable.material = RuptureMaterial.Create("Wood", 600f, 40e6f, 80e6f, 8e6f, 4e3f, 5e5f, 2e7f, BreakBehaviour.Fibrous, null);
            breakable.cutAhead = false;   // also checks a cut made at the moment of the blow
            breakable.holdTogether = false;

            var pebble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pebble.transform.position = new Vector3(-0.3f, 1.6f, -0.3f);
            pebble.transform.localScale = Vector3.one * 0.2f;
            pebble.AddComponent<Rigidbody>().mass = 0.5f;
            yield return TestScene.Seconds(1f);
            Assert.That(breakable.IsBroken, Is.False, "a pebble dropped on it does nothing");

            var weight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            weight.transform.position = new Vector3(0.2f, 6f, 0f);
            var body = weight.AddComponent<Rigidbody>();
            body.mass = 2000f;
            // It lands about a second later; a slow first frame must not fail the test.
            for (float until = Time.time + 4f; !breakable.IsBroken && Time.time < until;) yield return null;
            Assert.That(breakable.IsBroken, $"a two-tonne ball dropped from 5 m breaks it (ball at {weight.transform.position}, moving {body.linearVelocity}, t {Time.time}, needs {breakable.BreakEnergy} J)");
            Assert.That(breakable.Pieces.Count, Is.GreaterThan(5));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ASkinnedMeshBreaksInThePoseItHolds()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            // A cube skinned to one bone, the bone turned and moved: the pieces must be where the pose put it.
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshFilter>().sharedMesh;
            var mesh = Object.Instantiate(source);
            var weights = new BoneWeight[mesh.vertexCount];
            for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            mesh.boneWeights = weights;
            mesh.bindposes = new[] { Matrix4x4.identity };
            var figure = new GameObject("Figure");
            figure.transform.localScale = Vector3.one * 2f;
            var bone = new GameObject("Bone").transform;
            bone.SetParent(figure.transform, false);
            bone.SetLocalPositionAndRotation(new Vector3(0f, 3f, 0f), Quaternion.Euler(0f, 0f, 45f));
            var skin = figure.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = new[] { bone };
            skin.rootBone = bone;
            var breakable = figure.AddComponent<BreakableObject>();
            breakable.pieces = 12;
            breakable.holdTogether = false;
            yield return null;
            breakable.Break(bone.position, Vector3.zero);
            Assert.That(breakable.IsBroken);
            Assert.That(breakable.Pieces.Count, Is.GreaterThan(5));
            Vector3 middle = Vector3.zero; float mass = 0f;
            foreach (var p in breakable.Pieces) { middle += p.GetComponent<Renderer>().bounds.center * p.mass; mass += p.mass; }
            middle /= mass;
            Assert.That(Vector3.Distance(middle, bone.position), Is.LessThan(0.2f), "the pieces are where the pose put the mesh");
            Assert.That(mass, Is.EqualTo(8f * 2400f).Within(8f * 2400f * 0.03f), "a 2 m cube of concrete");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator HeldTogetherOnlyTheStruckPartBreaksAndTheRestStands()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            GameObject.CreatePrimitive(PrimitiveType.Plane);   // the ground
            var column = GameObject.CreatePrimitive(PrimitiveType.Cube);
            column.transform.position = new Vector3(0f, 1.5f, 0f);
            column.transform.localScale = new Vector3(0.6f, 3f, 0.6f);
            var breakable = column.AddComponent<BreakableObject>();
            breakable.pieces = 60;
            yield return TestScene.Seconds(1f);   // cut ahead in the background
            // A blow at the top corner, enough for a few pieces.
            var corner = new Vector3(0.3f, 2.9f, 0.3f);
            Assert.That(breakable.Strike(corner, Vector3.zero, breakable.BreakEnergy * 0.08f));
            int loose = breakable.Pieces.Count;
            Assert.That(loose, Is.InRange(1, 20), "only the pieces round the blow come loose");
            yield return TestScene.Seconds(1f);
            Assert.That(breakable.Pieces.Count, Is.EqualTo(loose), "the rest stands on its base");
            // A blow right through the middle: what stood above falls.
            Assert.That(breakable.Strike(new Vector3(0f, 1.5f, 0f), Vector3.zero, breakable.BreakEnergy * 0.5f));
            yield return null;
            bool fell = false;
            foreach (var body in Object.FindObjectsByType<Rigidbody>())
                if (body.GetComponent<RupturePiece>() && !body.isKinematic && body.mass > breakable.Mass * 0.1f) fell = true;
            Assert.That(fell, "the part above the break comes loose as one body");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABrokenObjectIsPutBackWholeAndBreaksAgain()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            foreach (bool held in new[] { false, true })
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = held ? "Held" : "Whole";
                cube.transform.position = new Vector3(held ? 5f : 0f, 0.5f, 0f);
                var body = cube.AddComponent<Rigidbody>();
                body.isKinematic = true;
                var breakable = cube.AddComponent<BreakableObject>();
                breakable.pieces = 16;
                breakable.holdTogether = held;
                breakable.pieceLife = 0f;
                int restored = 0;
                breakable.Restored += _ => restored++;
                yield return TestScene.Seconds(0.5f);
                var before = new System.Collections.Generic.HashSet<Transform>(Object.FindObjectsByType<Transform>());
                Vector3 stood = cube.transform.position;

                breakable.Break(stood + Vector3.up * 0.5f, Vector3.down * 3f, breakable.BreakEnergy * 4f);
                Assert.That(breakable.IsBroken);
                Assert.That(cube.GetComponent<MeshRenderer>().enabled, Is.False);
                yield return TestScene.Seconds(0.3f);
                cube.transform.position += Vector3.right;   // a game moved the hidden husk meanwhile

                breakable.Restore();
                yield return null;   // destroyed pieces leave at the end of the frame
                Assert.That(breakable.IsBroken, Is.False, $"{cube.name}: whole again");
                Assert.That(breakable.Pieces.Count, Is.Zero);
                Assert.That(restored, Is.EqualTo(1));
                Assert.That(cube.GetComponent<MeshRenderer>().enabled, $"{cube.name}: drawn again");
                Assert.That(cube.GetComponent<Collider>().enabled, $"{cube.name}: solid again");
                Assert.That(body.isKinematic && body.detectCollisions, $"{cube.name}: its body as it was");
                Assert.That(Vector3.Distance(cube.transform.position, stood), Is.LessThan(1e-4f), $"{cube.name}: where it started");
                // (The scene's own helpers, made on first use, stay: the debris, the manager. And those for its next break wait already, far up.)
                var left = new System.Collections.Generic.List<string>();
                foreach (var t in Object.FindObjectsByType<Transform>())
                    if (!before.Contains(t) && t.position.y < 5000f && !t.GetComponentInParent<RuptureDebris>() && !t.GetComponentInParent<RuptureManager>() && !t.GetComponentInParent<RubbleField>()) left.Add(t.name);
                Assert.That(left, Is.Empty, $"{cube.name}: no piece left behind");

                breakable.Break(stood, Vector3.zero, breakable.BreakEnergy * 4f);
                Assert.That(breakable.IsBroken, $"{cube.name}: breaks a second time");
                Assert.That(breakable.Pieces.Count, Is.GreaterThan(0));
                Assert.That(BreakableObject.RestoreAll(), Is.EqualTo(1));
                Assert.That(breakable.IsBroken, Is.False);
                yield return null;
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator WhatIsStruckBeforeItIsCutGoesFirst()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var all = new BreakableObject[60];
            for (int i = 0; i < all.Length; i++) all[i] = TestScene.Breakable(new Vector3(i * 2f, 5f, 0f), 400, true);
            var (struck, asked, last) = (all[^1], all[^2], all[^3]);
            Assert.That(struck.ApplyDamage(struck.BreakEnergy, struck.transform.position), "the blow is enough");
            Assert.That(struck.IsBroken, Is.False, "it is not cut yet, and breaks when it is");
            yield return new WaitUntil(() => struck.IsBroken);
            Assert.That(last.IsReady, Is.False, "those beside it still wait for their turn");
            asked.CutNext();
            yield return new WaitUntil(() => asked.IsReady);
            Assert.That(last.IsReady, Is.False, "and so they do when one is asked for");
            last.Break(last.transform.position, Vector3.zero);
            Assert.That(last.IsBroken && last.Pieces.Count > 200, "what has to break now is cut now");
            Object.Destroy(all[0].gameObject);
            Object.Destroy(all[^4].gameObject);
            yield return new WaitUntil(() => all.All(one => !one || one.IsReady || one.IsBroken));
            yield return new ExitPlayMode();
        }
    }
}
