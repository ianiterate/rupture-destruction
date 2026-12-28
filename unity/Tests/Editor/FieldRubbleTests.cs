using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>What a field does with the loose parts of buildings: it holds them in mid-air, and sets settled rubble moving.</summary>
    public class FieldRubbleTests : BakingTests
    {
        static RuptureField Field(Vector3 at, float radius, System.Action<RuptureField> set)
        {
            var go = new GameObject("Field");
            go.SetActive(false);
            go.transform.position = at;
            var field = go.AddComponent<RuptureField>();
            (field.radius, field.falloff, field.outward) = (radius, BlastFalloff.None, 0f);
            set(field);
            go.SetActive(true);
            return field;
        }

        // Its loose parts that lie on nothing yet, or on what is loose too.
        static BakedBody[] Loose(BakedBuilding building) => building.bodies.all.Where(b => b.active).ToArray();

        // The tower in play loses its ground floor.
        static BakedBuilding BringDown()
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.Break(new Vector3(-3f, 1.5f, 0f), 4f, Vector3.right * 4f);
            building.Break(new Vector3(3f, 1.5f, 0f), 4f, Vector3.left * 4f);
            return building;
        }

        /// <summary>A field stops a collapse in mid-air, keeps it there past the time after which other rubble is put down, and lets it go on as it went.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ACollapseHangsInTheAirAndGoesOn()
        {
            TestScene.WithGround();
            Bake(SampleTower.Create(Vector3.zero, 4));
            yield return new EnterPlayMode();
            var building = BringDown();
            yield return TestScene.Steps(35);
            var falling = Loose(building).Where(b => !b.frozen && b.rb.linearVelocity.y < -1f).ToArray();
            Assert.That(falling.Length, Is.GreaterThan(3), "it comes down");

            var field = Field(Vector3.zero, 60f, f => f.hold = true);
            yield return TestScene.Steps(60);      // (what was giving way goes on doing so)
            var hung = Loose(building).Where(b => b.left.Hangs).ToArray();
            var at = hung.Select(b => b.transform.position).ToArray();
            Assert.That(hung.Length, Is.GreaterThan(3));
            Assert.That(field.Moving, Is.EqualTo(hung.Length));
            Assert.That(Loose(building).All(b => b.rb.isKinematic), "nothing moves");
            yield return TestScene.Steps(400);     // (8 s: what a camera left behind is put down after 5)
            for (int i = 0; i < hung.Length; i++)
            {
                Assert.That(hung[i].left.Hangs, "it still hangs");
                Assert.That(hung[i].transform.position, Is.EqualTo(at[i]), "where it was");
            }

            var fastest = hung.OrderByDescending(b => b.radius).First();
            field.Stop();
            Assert.That(hung.Any(b => b.left.Hangs), Is.False);
            Assert.That(hung.Max(b => -b.rb.linearVelocity.y), Is.GreaterThan(1f), "it goes on as fast as it went");
            float high = fastest.transform.position.y;
            yield return TestScene.Steps(25);
            Assert.That(!fastest.active || fastest.transform.position.y < high - 0.1f, "and comes down");
            yield return TestScene.Seconds(6f);
            Assert.That(BakedBuilding.ActiveBodies, Is.LessThan(5), "it comes to rest as ever");
            yield return new ExitPlayMode();
        }

        /// <summary>Loose parts that leave after a while do not leave as long as they hang in a field.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatHangsDoesNotLeave()
        {
            TestScene.WithGround();
            Bake(SampleTower.Create(Vector3.zero, 4));
            yield return new EnterPlayMode();
            var building = BringDown();
            (building.pieceLife, building.pieceLifeBelow, building.pieceEnd) = (3f, 1e7f, PieceEnd.Remove);    // (all of them)
            yield return TestScene.Steps(35);
            var field = Field(Vector3.zero, 60f, f => f.hold = true);
            yield return TestScene.Steps(60);
            var hung = Loose(building).Where(b => b.left.Hangs).ToArray();
            Assert.That(hung.Length, Is.GreaterThan(3));
            yield return TestScene.Steps(250);
            Assert.That(hung.All(b => b.active && b.left.Hangs), "5 s later they still hang");
            field.Stop();
            yield return TestScene.Seconds(12f);
            Assert.That(BakedBuilding.ActiveBodies, Is.Zero, "and then they leave as ever");
            yield return new ExitPlayMode();
        }

        /// <summary>Any body can be held, and a wave holds it only while it goes by.</summary>
        [UnityTest]
        public IEnumerator AWaveHoldsWhatItPasses()
        {
            TestScene.Empty();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).AddComponent<Rigidbody>();
            ball.useGravity = false;
            ball.linearVelocity = Vector3.right * 2f;
            ball.angularVelocity = Vector3.up;
            Field(Vector3.left * 10f, 40f, f => (f.hold, f.waveSpeed, f.waveLength) = (true, 20f, 10f));
            yield return TestScene.Steps(20);
            Assert.That(ball.isKinematic, Is.False, "the wave is not there yet");
            yield return TestScene.Steps(15);
            Assert.That(ball.isKinematic, "now it is");
            float at = ball.position.x;
            yield return TestScene.Steps(5);
            Assert.That(ball.position.x, Is.EqualTo(at));
            yield return TestScene.Steps(30);
            Assert.That(ball.isKinematic, Is.False, "it has gone by");
            Assert.That(ball.linearVelocity.x, Is.EqualTo(2f).Within(0.05f));
            Assert.That(ball.angularVelocity.y, Is.EqualTo(1f).Within(0.1f));
            yield return new ExitPlayMode();
        }

        /// <summary>Settled rubble stays where it lies, unless a field may move it and pushes hard enough: then so many parts a step, the nearest first.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator SettledRubbleMovesOnlyWhenAskedTo([Values(false, true)] bool asked)
        {
            TestScene.WithGround();
            Bake(SampleTower.Create(Vector3.zero, 3));
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            var strong = Field(Vector3.zero, 40f, f => (f.forward, f.wakesRubble, f.fromStart, f.waveSpeed, f.waveLength) = (400f, asked, false, 200f, 5f));
            building.Collapse();
            yield return TestScene.Seconds(16f);
            int lies = BakedBuilding.FrozenBodies;
            Debug.Log($"SHAPE settled, a field may wake it {asked}: {lies} frozen, {building.bodies.MergedUses} merged");
            if (!asked)
            {
                Assert.That(Loose(building).All(b => b.rb.mass >= building.mergeBelowMass || b.elements.Count > 0 || PartRests.RestsOn(b) < 1), "what lies there is merged into the ground, as ever");
                strong.Fire();
                yield return TestScene.Steps(5);
                Assert.That(BakedBuilding.ActiveBodies, Is.Zero, "and what does not is left alone");
                yield return new ExitPlayMode();
                yield break;
            }

            Assert.That(lies, Is.GreaterThan(60), "its rubble is still there to be moved");
            var weak = Field(Vector3.zero, 40f, f => (f.forward, f.wakesRubble) = (3f, true));
            yield return TestScene.Steps(10);
            Assert.That(BakedBuilding.ActiveBodies, Is.Zero, "3 m/s2 is less than its weight holds");
            weak.gameObject.SetActive(false);

            strong.Fire();
            int before = BakedBuilding.ActiveBodies, most = 0;
            for (int i = 0; i < 30; i++)
            {
                yield return TestScene.Steps(1);
                most = Mathf.Max(most, strong.Moving);
                before = Mathf.Max(before, BakedBuilding.ActiveBodies);
            }

            Debug.Log($"SHAPE woken: up to {before} move at once, up to {most} in a step");
            Assert.That(before, Is.GreaterThan(lies / 2), "most of it goes");
            Assert.That(strong.Acting, Is.False);
            var middle = Loose(building).Where(b => !b.frozen).Average(b => b.rb.linearVelocity.z);
            Assert.That(middle, Is.GreaterThan(0.5f), "the way it is pushed");
            yield return TestScene.Seconds(8f);
            Assert.That(BakedBuilding.ActiveBodies, Is.LessThan(5), "and comes to rest again");
            yield return new ExitPlayMode();
        }

        /// <summary>A building that is taken away while rubble of its is on the way into the rubble field takes its parts out of the count once.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ABuildingThatGoesIsCountedOffOnce()
        {
            TestScene.WithGround();
            Bake(SampleTower.Create(Vector3.zero, 3));
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.Collapse();
            int steps = 0;
            while (!Loose(building).Any(BuildingRubble.IsMerging) && steps++ < 1000) yield return new WaitForFixedUpdate();
            Assert.That(Loose(building).Any(BuildingRubble.IsMerging), "some of it is on its way");
            Object.Destroy(building.gameObject);
            yield return TestScene.Steps(60);
            Assert.That(RubbleField.InFlight, Is.Zero, "and has arrived");
            Assert.That(BakedBuilding.FrozenBodies, Is.Zero, "nothing lies there");
            Assert.That(BakedBuilding.ActiveBodies, Is.Zero, "and nothing moves");
            yield return new ExitPlayMode();
        }
    }
}
