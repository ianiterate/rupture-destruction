using System.Collections;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// The quick start, end to end, as a new user would do it: the sample building, Bake, Play, a heavy ball.
    /// Needs nothing from any project but this package, so it is also the check that the package stands alone.
    /// </summary>
    public class QuickStartTests : BakingTests
    {
        [UnityTest]
        public IEnumerator TheSampleBuildingBakesStandsAndBreaks()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            var building = SampleBuilding.Create(Vector3.zero);
            var baked = Bake(building);
            Assert.That(baked.pieceCount, Is.GreaterThan(100), "the sample is cut into many parts");
            Assert.That(building.GetComponent<BakedBuilding>().structure, Is.EqualTo(baked));
            // The Inspector knows a bake is out of date by this fingerprint: steady while nothing changes, new when a piece moves.
            BreakableBuildingBaker.Gather(building, out _, out _, out var from);
            Assert.That(BreakableBuildingBaker.Fingerprint(building, from), Is.EqualTo(building.bakedFingerprint), "unchanged pieces match their bake");
            from[0].transform.position += Vector3.right * 0.1f;
            Assert.That(BreakableBuildingBaker.Fingerprint(building, from), Is.Not.EqualTo(building.bakedFingerprint), "a moved piece makes the bake out of date");
            from[0].transform.position -= Vector3.right * 0.1f;

            yield return new EnterPlayMode();
            var player = Object.FindAnyObjectByType<BakedBuilding>();
            int pieces = player.PieceCount;
            // Game time, not frames: a batch-mode run draws frames far faster than physics steps.
            yield return TestScene.Seconds(1f);
            Assert.That(player.StandingPieces, Is.EqualTo(pieces), "left alone, it stands");

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.localScale = Vector3.one * 1.6f;
            ball.transform.position = new Vector3(-3f, 1.8f, -5f);
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 8000f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = new Vector3(0f, 0f, 16f);
            yield return TestScene.Seconds(2f);
            int standing = player.StandingPieces;
            Assert.That(standing, Is.LessThan(pieces), "a heavy ball breaks pieces free");
            Assert.That(standing, Is.GreaterThan(pieces / 2), "one ball does not bring the building down");

            // Put back: every piece stands again, nothing of the collapse is left, and it breaks a second time.
            Object.Destroy(ball);
            int restored = 0;
            player.Restored += _ => restored++;
            Assert.That(BakedBuilding.RestoreAll(), Is.EqualTo(1));
            Assert.That(restored, Is.EqualTo(1));
            Assert.That(player.StandingPieces, Is.EqualTo(pieces), "restored, every piece stands again");
            Assert.That(player.StandingShare, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(BakedBuilding.ActiveBodies + BakedBuilding.FrozenBodies, Is.Zero, "no part of the collapse is left");
            Assert.That(player.Restore(), Is.False, "a whole building needs no restoring");
            yield return TestScene.Seconds(1f);
            Assert.That(player.StandingPieces, Is.EqualTo(pieces), "restored, it stands when left alone");
            Assert.That(player.Blast(new Vector3(0f, 1.5f, 0f), 5e6f), Is.GreaterThan(0f), "and it breaks again");
            Assert.That(player.StandingPieces, Is.LessThan(pieces));
            yield return new ExitPlayMode();
        }
    }
}
