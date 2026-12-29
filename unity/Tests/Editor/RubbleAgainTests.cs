using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Merged rubble is loose parts again where something strikes it, and only there (BakedBuilding.rubbleBreaks).</summary>
    public class RubbleAgainTests : BakingTests
    {
        const float BallRadius = 0.6f, BallSpeed = 30f;

        static void Stand(bool world, int storeys = 4)
        {
            TestScene.WithGround();
            var tower = SampleTower.Create(Vector3.zero, storeys);
            tower.GetComponent<BakedBuilding>().rubbleBreaks = true;
            Bake(tower);
            if (world) new GameObject("World").AddComponent<RuptureWorld>();
        }

        static BakedBuilding Building => Object.FindAnyObjectByType<BakedBuilding>();

        // Brought down, and left alone until all that will be merged is.
        static IEnumerator BringDown(BakedBuilding building, float wait = 16f)
        {
            building.Break(new Vector3(-3f, 1.5f, 0f), 3.5f, Vector3.right * 4f);
            building.Collapse(1f, 1f);
            yield return Steps(wait);
        }

        // So much of the building's own time: it runs with the physics steps, however many frames those take.
        static IEnumerator Steps(float seconds)
        {
            var building = Building;
            float until = building.Clock + seconds - (Time.fixedDeltaTime * 0.5f);
            while (building.Clock < until) yield return null;
        }

        static GameObject Throw(Vector3 at, Vector3 way, float mass = 2000f)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            RuptureWorld.Adopt(ball);
            ball.transform.localScale = Vector3.one * (BallRadius * 2f);
            ball.transform.position = at - way * 8f;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = mass;
            ball.AddComponent<RuptureProjectile>();
            body.linearVelocity = way * BallSpeed;
            return ball;
        }

        static int Loose(BakedBuilding building) => building.bodies.all.Count(b => b.active);

        // The parts that lie with nothing at all under their middle, loose or merged.
        static int OnNothing(BakedBuilding building)
        {
            Physics.SyncTransforms();
            int count = building.bodies.all.Count(b => b.active && b.frozen && PartRests.RestsOn(b) < 0);
            // (Merged, it cannot be told from its own collider: something else has to be just under it.)
            var boxes = building.memory.Heaps.SelectMany(h => h.Boxes).ToList();
            foreach (var box in boxes)
                if (box.min.y > 0.1f && !boxes.Any(b => b != box && b.min.y < box.min.y && Touch(b, box)) && !building.bodies.all.Any(b => b.active && Touch(BuildingBodies.BoxRound(b), box))) count++;
            return count;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ItBreaksWhereItIsStruckAndOnlyThere()
        {
            Stand(world: false);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Building;
            yield return BringDown(building);
            int merged = building.memory.Count, loose = Loose(building), triangles = RubbleField.Triangles, broke = 0;
            Debug.Log($"SHAPE rubble again: {merged} parts merged in {building.memory.Heaps.Count} heaps, {loose} loose, {triangles} triangles, {RubbleField.Renderers} renderers");
            Assert.That(merged, Is.GreaterThan(60), "most of it is merged");
            var heap = building.memory.Heaps.OrderByDescending(h => h.Count).First();
            Vector3 at = heap.Boxes.OrderByDescending(b => b.max.y).First().center;
            var far = building.memory.Heaps.Where(h => !h.IsReached(at, 5f)).ToList();
            building.Broke += (n, _) => broke += n;
            Throw(at, new Vector3(0.3f, -1f, 0f).normalized);
            int most = 0;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                most = Mathf.Max(most, Loose(building));
            }

            int left = far.Count(building.memory.Heaps.Contains);
            Debug.Log($"SHAPE rubble again: struck, {left} of the {far.Count} heaps further than 5 m off are as they were, {building.memory.Count} still merged, {most} loose at most, {broke} pieces broke, {RubbleField.Triangles} triangles");
            Assert.That(broke, Is.GreaterThan(0), "the blow broke something");
            Assert.That(building.memory.Heaps.Contains(heap), Is.False, "the heap that was struck is loose parts");
            Assert.That(left, Is.GreaterThan(far.Count * 0.9f), "the rubble further off was left alone");
            Assert.That(RubbleField.Triangles, Is.LessThan(triangles), "and what came loose is not drawn as rubble any more");
            yield return Steps(12f);
            Debug.Log($"SHAPE rubble again: later {building.memory.Count} merged, {Loose(building)} loose, {OnNothing(building)} on nothing");
            Assert.That(Loose(building), Is.LessThan(most), "what lies still again is merged again");
            Assert.That(OnNothing(building), Is.LessThan(3), "nothing hangs in the air");
            building.Restore();
            Assert.That(building.memory.Count, Is.Zero, "a building that is put back remembers nothing");
            Assert.That(building.StandingShare, Is.EqualTo(1f));
            Throw(at, Vector3.down);
            yield return Steps(1f);
            Assert.That(building.memory.Count, Is.Zero);
            yield return new ExitPlayMode();
        }

        /// <summary>The bottom of the heap is taken away, a bite at a time: what lay on it comes down.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatLiesOnTopComesDown()
        {
            Stand(world: false, storeys: 6);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Building;
            yield return BringDown(building);
            int before = OnNothing(building);
            // Under the highest of it, in the lowest metre.
            var top = building.memory.Heaps.SelectMany(h => h.Boxes).OrderByDescending(b => b.max.y).First();
            float was = top.max.y;
            Debug.Log($"SHAPE rubble on top: highest at {was:0.00} m, {building.memory.Count} merged, {before} on nothing");
            Assert.That(was, Is.GreaterThan(1.5f), "there is a heap");
            for (int bite = 0; bite < 6; bite++)
            {
                building.Remove(new Vector3(top.center.x, 0.4f, top.center.z), 2.5f);
                yield return Steps(0.5f);
            }

            yield return Steps(8f);
            float now = 0f;
            foreach (var box in building.memory.Heaps.SelectMany(h => h.Boxes)) if (Over(box, top.center)) now = Mathf.Max(now, box.max.y);
            foreach (var body in building.bodies.all) if (body.active && Over(BuildingBodies.BoxRound(body), top.center)) now = Mathf.Max(now, BuildingBodies.BoxRound(body).max.y);
            int after = OnNothing(building);
            Debug.Log($"SHAPE rubble on top: highest there now {now:0.00} m, {after} on nothing");
            Assert.That(now, Is.LessThan(was - 0.5f), "the top has come down");
            Assert.That(after, Is.LessThanOrEqualTo(before + 1), "nothing is left hanging over the hole");
            yield return new ExitPlayMode();
        }

        /// <summary>A recording that began after it was all merged shows what came back where it lay, and not a hole in the rubble.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ARecordingShowsWhatCameBack()
        {
            Stand(world: false);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = Building;
            yield return BringDown(building);
            building.mergeSettledAfter = 100f;      // (so that nothing more is merged while it is counted)
            yield return Steps(1f);
            var recorder = new GameObject("Recorder").AddComponent<RuptureRecorder>();
            recorder.Record();
            yield return TestScene.Frames(10);
            int whole = Shown(building), parts = building.memory.Count;
            Vector3 at = building.memory.Heaps.OrderByDescending(h => h.Count).First().box.center;
            Throw(at, new Vector3(0.3f, -1f, 0f).normalized);
            yield return Steps(1.5f);
            recorder.Stop();
            int after = Shown(building), rubble = RubbleField.Triangles;
            recorder.Play();
            yield return TestScene.Frames(3);
            Debug.Log($"SHAPE rubble again, recorded: {whole} indices shown before the blow, {after} after it, {Shown(building)} as it is played back from the start; {parts - building.memory.Count} parts came back");
            Assert.That(parts - building.memory.Count, Is.GreaterThan(5), "some came back");
            Assert.That(after, Is.Not.EqualTo(whole));
            Assert.That(Shown(building), Is.EqualTo(whole), "played back from the start all of it lies there again");
            building.Break(at, 3f, Vector3.zero);
            Assert.That(RubbleField.Triangles, Is.EqualTo(rubble), "and nothing wakes while it plays");
            yield return new ExitPlayMode();
        }

        static int Shown(BakedBuilding building) => building.drawing.DrawnNow + (RubbleField.Triangles * 3);

        static bool Touch(Bounds one, Bounds other)
        {
            one.Expand(0.1f);
            return one.Intersects(other);
        }

        static bool Over(Bounds box, Vector3 at) => box.min.x < at.x && box.max.x > at.x && box.min.z < at.z && box.max.z > at.z;

        /// <summary>With a Rupture World the same blows on the rubble end in the same place, however the frames fall.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheSameBlowsEndTheSame()
        {
            Stand(world: true);
            yield return new EnterPlayMode();
            var building = Building;
            var sums = new List<uint>();
            for (int round = 0; round < 3; round++)
            {
                // (Frames of one step, of a third of one and of a seventh: joins and drawing fall elsewhere each time.)
                Time.captureDeltaTime = Time.fixedDeltaTime * (round == 0 ? 1f : round == 1 ? 0.33f : 0.14f);
                yield return TestScene.Frames(20 + 7 * round);
                yield return BringDown(building);
                int merged = building.memory.Count;
                var dice = new System.Random(7);
                for (int blow = 0; blow < 14; blow++)
                {
                    var at = new Vector3((float)(dice.NextDouble() - 0.5) * 14f, 0.6f, (float)(dice.NextDouble() - 0.5) * 14f);
                    var ball = Throw(at, Quaternion.Euler(25f, (float)dice.NextDouble() * 360f, 0f) * Vector3.forward);
                    yield return Steps(0.4f);
                    ball.SetActive(false);
                    Object.Destroy(ball);
                }

                yield return Steps(6f);
                uint sum = Checksum(building);
                Debug.Log($"SHAPE rubble again, round {round + 1}: {merged} merged before, {building.memory.Count} after, {Loose(building)} loose, checksum {sum:x8}");
                sums.Add(sum);
                BakedBuilding.RestoreAll();
            }

            Assert.That(sums.Distinct().Count(), Is.EqualTo(1), "every round ends the same");
            yield return new ExitPlayMode();
        }

        // Where everything is, loose and merged, to the last bit.
        static uint Checksum(BakedBuilding building)
        {
            uint sum = 2166136261;
            void Add(float f) => sum = (sum ^ (uint)System.BitConverter.SingleToInt32Bits(f)) * 16777619;
            void AddPoint(Vector3 p) { Add(p.x); Add(p.y); Add(p.z); }
            foreach (var body in building.bodies.all)
            {
                if (!body.active) continue;
                AddPoint(body.rb.position);
                AddPoint(body.rb.rotation.eulerAngles);
            }

            foreach (var heap in building.memory.Heaps) foreach (var box in heap.Boxes) AddPoint(box.center);
            return sum;
        }
    }
}
