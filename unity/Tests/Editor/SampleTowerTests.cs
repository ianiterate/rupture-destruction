using System.Collections;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The sample tower: built from pieces no larger than a bay, and brought down by one ball through a band of it.</summary>
    public class SampleTowerTests : BakingTests
    {
        // The height of the tallest loose part over 15 t, m (the ball aside).
        static float TallestLoosePart()
        {
            float tallest = 0f;
            foreach (var body in Object.FindObjectsByType<Rigidbody>())
            {
                if (body.mass < 15000f || body.GetComponent<RuptureProjectile>()) continue;
                var bounds = new Bounds(body.worldCenterOfMass, Vector3.zero);
                foreach (var c in body.GetComponentsInChildren<Collider>()) if (c.enabled) bounds.Encapsulate(c.bounds);
                tallest = Mathf.Max(tallest, bounds.size.y);
            }
            return tallest;
        }

        [UnityTest]
        public IEnumerator ABallThroughABandOfTheTowerBringsItDownAndAHoleInItsWallDoesNot()
        {
            TestScene.WithGround();
            var tower = SampleTower.Create(Vector3.zero);
            var baked = Bake(tower);
            Assert.That(baked.pieceCount, Is.GreaterThan(3000), "it is built of many small pieces");
            Assert.That(tower.GetComponent<BakedBuilding>().debrisBelow, Is.EqualTo(SampleTower.CrumbleBelow), "the bake keeps the setting that makes it crumble");

            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            new GameObject("Dust").AddComponent<RuptureDust>();

            // A storey does not go in one instant: no single break takes out a large part of one.
            int largest = 0;
            building.Broke += (pieces, _) => largest = Mathf.Max(largest, pieces);

            // A blow that opens one bay of the wall: the tower stands.
            building.Break(new Vector3(-1.5f, 14.5f, -4.7f), 1.4f, Vector3.forward * 4f);
            for (int i = 0; i < 100; i++) yield return null;
            Assert.That(building.StandingShare, Is.GreaterThan(0.9f), "a hole in its wall leaves it standing");

            // A heavy ball right through it takes out a band of its columns: what is above comes down.
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.localScale = Vector3.one * 2.8f;
            ball.transform.position = new Vector3(-1.5f, 15f, -45f);
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 60000f;
            body.linearVelocity = new Vector3(0f, 6.5f, 32f);
            ball.AddComponent<RuptureProjectile>();
            for (int i = 0; i < 900 && building.StandingShare > 0.1f; i++) yield return null;
            Assert.That(building.StandingShare, Is.LessThan(0.1f), "the tower came down");
            Debug.Log($"SHAPE largest break {largest} pieces");
            Assert.That(largest, Is.LessThan(baked.pieceCount / 12 / 2), "storeys break across, none pops out whole");
            // It is heavy: what was cut off is crushed where it lands, no block of storeys rolls away whole.
            // (The last of it may still be going over seconds after the rest is down: it is looked at once it has had the time to land.)
            float tallest = float.MaxValue;
            for (int i = 0; i < 700 && tallest > 6f; i++) { yield return null; tallest = TallestLoosePart(); }
            Assert.That(tallest, Is.LessThan(6f), "no part of several storeys is left in one piece");
            Assert.That(Object.FindAnyObjectByType<RuptureDust>().ChipsThrown, Is.GreaterThan(0), "with chips");

            // What lies loose is drawn as one mesh per material: far fewer calls than a draw per piece.
            yield return null;
            int merged = building.DrawCalls;
            building.mergeDraws = false;
            yield return null;
            yield return null;
            int apart = building.DrawCalls;
            building.mergeDraws = true;
            Debug.Log($"Draw calls for the fallen tower: {merged} merged, {apart} with a draw per piece");
            Assert.That(apart, Is.GreaterThan(merged * 4), "merged, the rubble takes a fraction of the draw calls (glass keeps a draw per piece)");
            yield return new ExitPlayMode();
        }
    }
}
