using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Damage that adds up, pieces that break again, prepared versions, and how pieces leave.</summary>
    public class DamageAndPiecesTests
    {
        [UnityTest]
        public IEnumerator DamageAddsUpUntilItBreaks()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero);
            int told = 0;
            cube.Damaged += (_, _) => told++;
            float blow = cube.BreakEnergy * 0.4f;
            Assert.That(cube.ApplyDamage(blow, Vector3.zero), Is.False);
            Assert.That(cube.DamageShare, Is.EqualTo(0.4f).Within(1e-3f));
            Assert.That(cube.ApplyDamage(blow, Vector3.zero), Is.False);
            Assert.That(cube.Damage, Is.EqualTo(blow * 2f).Within(1f));
            Assert.That(told, Is.EqualTo(2));
            Assert.That(cube.ApplyDamage(blow, Vector3.zero), Is.True, "the third blow takes it past what breaks it");
            yield return TestScene.Seconds(1f);
            Assert.That(cube.IsBroken);
            Assert.That(cube.Damage, Is.Zero);

            // By collisions: off, a weak knock leaves nothing; on, each one is remembered.
            var crate = TestScene.Breakable(new Vector3(10f, 0f, 0f));
            crate.damageAddsUp = true;
            var mine = crate.gameObject.AddComponent<Rigidbody>();
            mine.isKinematic = true;
            for (int i = 0; i < 3 && !crate.IsBroken; i++)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.transform.localScale = Vector3.one * 0.4f;
                ball.transform.position = new Vector3(10f, 2f, 0f);
                var body = ball.AddComponent<Rigidbody>();
                body.useGravity = false;
                // Each ball carries half of what breaks it.
                body.mass = 100f;
                body.linearVelocity = Vector3.down * Mathf.Sqrt(crate.BreakEnergy / body.mass);
                yield return TestScene.Seconds(0.5f);
                Object.Destroy(ball);
                if (i == 0) Assert.That(crate.IsBroken, Is.False, "one ball is not enough");
                if (i == 0) Assert.That(crate.Damage, Is.GreaterThan(0f), "but it leaves its mark");
            }
            yield return TestScene.Seconds(0.5f);
            Assert.That(crate.IsBroken, "a few balls are");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PiecesBreakAgainAndAllGoBackOnRestore()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cube = TestScene.Breakable(Vector3.zero, 8, true);
            cube.breakAgain = 1; cube.againMinSize = 0f;
            yield return TestScene.Seconds(0.5f);
            cube.Break(Vector3.zero, Vector3.zero);
            int first = cube.Pieces.Count;
            var child = cube.Pieces[0].GetComponent<BreakableObject>();
            Assert.That(child, Is.Not.Null, "each piece can break again");
            Assert.That(child.pieces, Is.EqualTo(3), "into fewer pieces than its parent");
            Assert.That(child.breakAgain, Is.Zero, "and no deeper than asked");
            Assert.That(child.Mass, Is.EqualTo(cube.Pieces[0].mass).Within(0.01f * child.Mass));
            child.Break(child.transform.position, Vector3.zero);
            Assert.That(child.Pieces.Count, Is.GreaterThanOrEqualTo(2));
            yield return null;
            Assert.That(Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude).Length, Is.GreaterThan(first), "the piece is now several");
            Assert.That(BreakableObject.RestoreAll(), Is.EqualTo(1), "only the object itself is restored, not its pieces one by one");
            yield return null;
            // (But for the pieces that wait, switched off, for its next break.)
            Assert.That(Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include).Length - cube.Ahead.Count, Is.Zero, "restored, nothing of either break is left");
            Assert.That(cube.IsBroken, Is.False);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ItBreaksIntoAPreparedVersion()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var version = new GameObject("Broken crate");
            for (int i = 0; i < 3; i++)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.transform.SetParent(version.transform, false);
                part.transform.localPosition = new Vector3(0f, (i - 1) * 0.34f, 0f);
                part.transform.localScale = new Vector3(1f, 0.32f, 1f);
            }
            version.SetActive(false);
            var cube = TestScene.Breakable(new Vector3(0f, 5f, 0f));
            cube.brokenVersions.Add(version);
            cube.Break(cube.transform.position, Vector3.zero);
            Assert.That(cube.IsBroken);
            Assert.That(cube.Pieces.Count, Is.EqualTo(3), "its pieces are the prepared ones");
            float mass = 0f;
            foreach (var p in cube.Pieces) { mass += p.mass; Assert.That(p.gameObject.activeInHierarchy); }
            Assert.That(mass, Is.EqualTo(cube.Mass).Within(cube.Mass * 0.01f), "sharing its mass");
            Assert.That(version.activeSelf, Is.False, "the prepared version itself is left as it was");
            cube.Restore();
            yield return null;
            Assert.That(Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude).Length, Is.Zero);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PiecesLeaveAsToldAndTheirNumberIsCapped()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Physics.gravity = Vector3.zero;
            var shrinking = TestScene.Breakable(Vector3.zero);
            shrinking.pieceLife = 0.3f; shrinking.pieceEnd = PieceEnd.Shrink; shrinking.endTime = 0.3f;
            shrinking.Break(Vector3.zero, Vector3.zero);
            int made = shrinking.Pieces.Count;
            Assert.That(RuptureManager.LoosePieces, Is.EqualTo(made));
            var one = shrinking.Pieces[0].transform;
            yield return TestScene.Seconds(0.45f);
            Assert.That(one, "half way through shrinking it is still there");
            Assert.That(one.localScale.x, Is.LessThan(0.95f), "but smaller");
            yield return TestScene.Seconds(0.6f);
            Assert.That(RuptureManager.LoosePieces, Is.Zero, "then gone");
            foreach (var p in shrinking.Pieces) Assert.That(p == null);

            var freezing = TestScene.Breakable(new Vector3(10f, 0f, 0f));
            freezing.pieceLife = 0.2f; freezing.pieceEnd = PieceEnd.Freeze;
            freezing.Break(freezing.transform.position, Vector3.zero);
            var kept = new List<GameObject>();
            foreach (var p in freezing.Pieces) kept.Add(p.gameObject);
            yield return TestScene.Seconds(0.6f);
            foreach (var go in kept)
            {
                Assert.That(go, "a frozen piece stays as scenery");
                Assert.That(go.GetComponent<Rigidbody>() == null, "with no body");
                Assert.That(go.GetComponent<Collider>().enabled, "still solid");
            }

            RuptureManager.Instance.maxLoosePieces = 5;
            var many = TestScene.Breakable(new Vector3(20f, 0f, 0f), 20);
            many.Break(many.transform.position, Vector3.zero);
            Assert.That(many.Pieces.Count, Is.GreaterThan(10));
            yield return TestScene.Seconds(1f);
            Assert.That(RuptureManager.LoosePieces, Is.LessThanOrEqualTo(5), "the oldest left to keep to the limit");
            Physics.gravity = new Vector3(0f, -9.81f, 0f);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ABreakBudgetSpreadsBreaksOverFrames()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            var cubes = new List<BreakableObject>();
            for (int i = 0; i < 6; i++) cubes.Add(TestScene.Breakable(new Vector3(i * 3f, 0f, 0f), 30, true));
            yield return TestScene.Seconds(1f);
            RuptureManager.Instance.breakBudget = 0.001f;
            foreach (var c in cubes) c.ApplyDamage(c.BreakEnergy * 2f, c.transform.position);
            int atOnce = cubes.FindAll(c => c.IsBroken).Count;
            Assert.That(atOnce, Is.EqualTo(1), "the first spends the frame's time; the rest wait");
            int frames = 0;
            while (cubes.Exists(c => !c.IsBroken) && frames < 200) { frames++; yield return null; }
            Assert.That(cubes.TrueForAll(c => c.IsBroken), "all break in the end");
            Assert.That(frames, Is.GreaterThanOrEqualTo(5), "one a frame");
            yield return new ExitPlayMode();
        }
    }
}
