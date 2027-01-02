using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Pieces of broken objects that are drawn together: they look as they do alone, and go back to drawing themselves when they must.</summary>
    public class MergedLooseTests
    {
        const int Width = 640, Height = 400;

        [TearDown]
        public void PutBack()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            ShaderUtil.allowAsyncCompilation = true;
            TestScene.UseBuiltIn();
        }

        static RuptureManager Manager(bool merge = true)
        {
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            manager.mergeLoosePieces = merge;
            return manager;
        }

        static BreakableObject Block(Vector3 at, int pieces, bool held = false, bool asInTheEditor = false)
        {
            var go = TestScene.Cube("Block", at, new Vector3(2f, 2f, 0.6f));
            go.SetActive(false);
            var block = go.AddComponent<BreakableObject>();
            block.pieces = pieces;
            block.holdTogether = held;
            // (As it is for an object that is made breakable in the Inspector: the pieces keep all texture coordinates, and Unity's cube has two sets.)
            block.keepSurface = asInTheEditor;
            go.SetActive(true);
            return block;
        }

        static void Burst(BreakableObject block) => block.Break(block.transform.position, new Vector3(2f, 1f, 0f), block.BreakEnergy);

        // (A frame takes in what it has time for.)
        static IEnumerator Joined(int atLeast)
        {
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && MergedLoose.Pieces < atLeast;) yield return null;
            Assert.That(MergedLoose.Pieces, Is.GreaterThanOrEqualTo(atLeast), "they are drawn together");
            yield return null;
        }

        static void NeedsTheCard()
        {
            if (!MergedCard.IsPossible) Assert.Ignore("This graphics card cannot put pieces in their places.");
        }

        static List<MeshRenderer> Hidden() => Object.FindObjectsByType<MeshRenderer>().Where(r => r.forceRenderingOff).ToList();

        static int Differs(Color32[] a, Color32[] b) => a.Zip(b, (p, q) => Mathf.Max(Mathf.Abs(p.r - q.r), Mathf.Abs(p.g - q.g), Mathf.Abs(p.b - q.b))).Count(d => d > 8);

        [UnityTest, Timeout(600000)]
        public IEnumerator TheyLookAsTheyDoAlone([Values] bool universal, [Values] bool held, [Values] bool asInTheEditor)
        {
            NeedsTheCard();
            if (universal && !TestScene.UseUniversal()) Assert.Ignore("This project has no Universal RP.");
            TestScene.WithGround(60f, 60f);
            yield return new EnterPlayMode();
            ShaderUtil.allowAsyncCompilation = false;
            Object.FindAnyObjectByType<Light>().shadows = LightShadows.Hard;
            var manager = Manager();
            var block = Block(Vector3.up * 1.5f, 300, held, asInTheEditor);
            while (!block.IsReady) yield return null;
            if (held) block.Strike(block.transform.position, Vector3.forward * 4f, block.BreakEnergy * 0.3f);
            else Burst(block);
            yield return Joined(200);
            // (Its cracks show a few frames after the blow.)
            yield return TestScene.Frames(60);
            Time.timeScale = 0f;
            yield return null;
            var camera = Camera.main;
            camera.transform.position = new Vector3(3f, 3f, -5f);
            camera.transform.LookAt(Vector3.up);
            camera.enabled = false;
            yield return null;
            Assert.That(MergedLoose.Draws, Is.LessThan(8));
            int together = MergedLoose.Pieces;
            var merged = TestScene.Picture(camera, Width, Height);
            manager.mergeLoosePieces = false;
            yield return null;
            Assert.That(Hidden(), Is.Empty, "each draws itself again");
            var alone = TestScene.Picture(camera, Width, Height);
            foreach (var piece in Object.FindObjectsByType<MergedPiece>()) piece.GetComponent<MeshRenderer>().enabled = false;
            var none = TestScene.Picture(camera, Width, Height);
            int off = Differs(merged, alone);
            Debug.Log($"LOOSE universal {universal}, held {held}: {together} pieces, {off} pixels differ, {Differs(alone, none)} without them");
            Assert.That(Differs(alone, none), Is.GreaterThan(3000), "they are in the picture");
            Assert.That(off, Is.LessThan(Width * Height / 1000), "the same picture");
            yield return new ExitPlayMode();
        }

        // A shader of the game's own may show the second set of texture coordinates, so nothing with two sets is merged in it.
        [Test]
        public void OnlyWhatNoShaderReadsIsLeftOut()
        {
            var standard = new Material(Shader.Find("Standard"));
            Assert.That(MergedCoordinates.AreFor(standard));
            standard.SetFloat("_UVSec", 1f);
            Assert.That(MergedCoordinates.AreFor(standard), Is.False, "its details lie by the second set");
            var other = new Material(Shader.Find("Unlit/Texture"));
            Assert.That(MergedCoordinates.AreFor(other), Is.False, "not one of those that are known");
            Object.DestroyImmediate(standard);
            Object.DestroyImmediate(other);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FewPiecesDrawThemselves()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager();
            var block = Block(Vector3.zero, 40);
            while (!block.IsReady) yield return null;
            Burst(block);
            yield return TestScene.Frames(30);
            Assert.That(MergedLoose.Pieces, Is.Zero);
            Assert.That(Hidden(), Is.Empty);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OffItDoesNothingAndCanBeSwitchedOnInPlay()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            var manager = Manager(false);
            var block = Block(Vector3.zero, 250);
            while (!block.IsReady) yield return null;
            Burst(block);
            yield return TestScene.Frames(20);
            Assert.That(Object.FindObjectsByType<MergedPiece>(), Is.Empty);
            manager.mergeLoosePieces = true;
            yield return Joined(200);
            Assert.That(Hidden().Count, Is.EqualTo(MergedLoose.Pieces), "what is drawn together does not draw itself");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhatLiesStillCostsNothing()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager();
            var block = Block(Vector3.zero, 250);
            while (!block.IsReady) yield return null;
            Burst(block);
            foreach (var body in block.Pieces) body.isKinematic = true;
            yield return Joined(block.Pieces.Count);
            yield return TestScene.Frames(5);
            int before = MergedLoose.Gatherings;
            yield return TestScene.Frames(10);
            Assert.That(MergedLoose.Gatherings, Is.EqualTo(before), "nothing moved");
            Assert.That(MergedLoose.Draws, Is.GreaterThan(0), "and all is drawn");
            block.Pieces[3].transform.position += Vector3.up;
            yield return TestScene.Frames(2);
            int moved = MergedLoose.Gatherings;
            Assert.That(moved, Is.GreaterThan(before), "one moved");
            // (It is smoothed from one physics step to the next, which takes a few frames.)
            yield return TestScene.Steps(3);
            moved = MergedLoose.Gatherings;
            yield return TestScene.Frames(10);
            Assert.That(MergedLoose.Gatherings, Is.EqualTo(moved), "and lies still again");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PiecesGoAndComeBack()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager();
            var block = Block(Vector3.zero, 250);
            while (!block.IsReady) yield return null;
            Burst(block);
            int all = block.Pieces.Count;
            yield return Joined(all);
            var pieces = block.Pieces.Select(b => b.gameObject).ToList();

            pieces[0].SetActive(false);
            Object.Destroy(pieces[1]);
            yield return null;
            Assert.That(MergedLoose.Pieces, Is.EqualTo(all - 2), "one switched off and one destroyed");
            pieces[0].SetActive(true);
            yield return Joined(all - 1);

            var copy = Object.Instantiate(pieces[2]);
            yield return Joined(all);
            Assert.That(copy.GetComponent<MergedPiece>().Lot, Is.Not.Null, "a copy the game made");
            Object.Destroy(copy);

            pieces[3].layer = 4;
            yield return TestScene.Frames(60);
            Assert.That(pieces[3].GetComponent<MergedPiece>().Lot.Of.Layer, Is.EqualTo(4), "it is drawn on its new layer");

            block.Restore();
            yield return TestScene.Frames(3);
            Assert.That(MergedLoose.Pieces, Is.Zero, "put back whole");
            Assert.That(Hidden(), Is.Empty);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator APieceWithAnotherMaterialShowsIt()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager();
            var block = Block(Vector3.zero, 250);
            while (!block.IsReady) yield return null;
            Burst(block);
            yield return Joined(block.Pieces.Count);
            var own = block.Pieces[5].GetComponent<MeshRenderer>();
            RuptureManager.DrawAlone(own.gameObject);
            Assert.That(own.forceRenderingOff, Is.False, "at once");

            own = block.Pieces[6].GetComponent<MeshRenderer>();
            var red = new Material(own.sharedMaterial);
            own.sharedMaterials = Enumerable.Repeat(red, own.sharedMaterials.Length).ToArray();
            yield return TestScene.Frames(60);
            var piece = own.GetComponent<MergedPiece>();
            Assert.That(piece.Shares.All(s => piece.Lot.Wears(s, red)), "without a word to Rupture, a little later");

            Object.Destroy(red);
            yield return TestScene.Frames(2);
            Assert.That(own.forceRenderingOff, Is.False, "its material is gone");

            own = block.Pieces[7].GetComponent<MeshRenderer>();
            own.SetPropertyBlock(Tint());
            yield return TestScene.Frames(60);
            Assert.That(own.forceRenderingOff, Is.False, "one with properties of its own draws itself");
            yield return new ExitPlayMode();
        }

        static MaterialPropertyBlock Tint()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", Color.green);
            return block;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhatComesLooseGoesOnBeingDrawn()
        {
            NeedsTheCard();
            TestScene.Empty();
            yield return new EnterPlayMode();
            Manager();
            var wall = Block(Vector3.zero, 300, true);
            while (!wall.IsReady) yield return null;
            wall.Strike(wall.transform.position, Vector3.forward * 4f, wall.BreakEnergy * 0.2f);
            int all = wall.Held.objects.Length;
            yield return Joined(all);
            wall.Strike(wall.transform.position + Vector3.right * 0.5f, Vector3.forward * 4f, wall.BreakEnergy * 0.3f);
            yield return TestScene.Frames(5);
            Assert.That(MergedLoose.Pieces, Is.EqualTo(all), "standing or loose, each is still drawn once");
            Assert.That(Hidden().Count, Is.EqualTo(all));
            yield return new ExitPlayMode();
        }

        // (The manual says so: also in a scene without a manager, and it is ready before the blow.)
        [UnityTest]
        public IEnumerator ItIsOnUnlessTurnedOffAlsoWithoutAManager()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.up, 200, true);
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !cube.PiecesWait;) yield return null;
            yield return null;
            var made = Object.FindAnyObjectByType<RuptureManager>();
            Assert.That(made && made.GetComponent<MergedLoose>(), "what draws them is there before the blow");
            cube.Break(cube.transform.position, Vector3.zero);
            yield return Joined(150);
            yield return new ExitPlayMode();
        }

        // What was made for a scene that had none gives way to one that comes later, until something has used it.
        [UnityTest]
        public IEnumerator AManagerThatComesLaterCounts()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.up, 200, true);
            // (What bursts asks it for a layer as soon as its pieces are made, and then it has been used.)
            cube.holdTogether = true;
            for (float since = Time.realtimeSinceStartup; Time.realtimeSinceStartup - since < 30f && !cube.PiecesWait;) yield return null;
            Assert.That(Object.FindAnyObjectByType<RuptureManager>(), "one was made");
            var own = Manager(false);
            yield return null;
            Assert.That(Object.FindObjectsByType<RuptureManager>().Single(), Is.SameAs(own));
            Assert.That(RuptureManager.Instance, Is.SameAs(own));
            cube.Break(cube.transform.position, Vector3.down, cube.BreakEnergy * 3f);
            yield return TestScene.Seconds(1f);
            Assert.That(MergedLoose.Pieces, Is.Zero, "its settings are followed");
            yield return new ExitPlayMode();
        }
    }
}
