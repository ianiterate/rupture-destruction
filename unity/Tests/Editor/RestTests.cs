using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A big part breaks where it lands. What has come to rest lies as it is, and what is only propped comes down in parts, not in one burst.</summary>
    public class RestTests : BakingTests
    {
        const int LongStill = 15;   // steps: 0.3 s

        // Four walls of brick round a hollow, 4.6 m wide.
        static void Chimney(float high)
        {
            const float Side = 4.6f, Thick = 0.45f, Course = 1.2f;
            var root = new GameObject("Chimney");
            for (int s = 0; s * Course < high - 0.1f; s++)
                for (int d = -1; d <= 1; d += 2)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float y = (s + 0.5f) * Course;
                        TestScene.Part(root, $"x{s} {d} {k}", new Vector3(d * (Side - Thick) / 2f, y, k * Side / 4f), new Vector3(Thick, Course, Side / 2f));
                        TestScene.Part(root, $"z{s} {d} {k}", new Vector3(k * (Side - 2f * Thick) / 4f, y, d * (Side - Thick) / 2f), new Vector3((Side - 2f * Thick) / 2f, Course, Thick));
                    }
            var player = Bake(root, "Brick");
            player.strain = true;
            player.tippingMargin = 0.4f;
            player.crushAbove = 3f;
        }

        // A solid block of cubes on short feet, that comes loose in one part when these go.
        static void OnFeet(int wide, int high, int deep, float cube)
        {
            var root = new GameObject("Block");
            for (int x = 0; x < wide; x++)
                for (int z = 0; z < deep; z++)
                {
                    var at = new Vector3((x + 0.5f - wide / 2f) * cube, 0f, (z + 0.5f - deep / 2f) * cube);
                    TestScene.Part(root, $"Foot {x} {z}", at + Vector3.up * 0.2f, new Vector3(0.5f, 0.4f, 0.5f)).AddComponent<BreakableElement>().cut = BreakableElement.CutMode.KeepWhole;
                    for (int y = 0; y < high; y++) TestScene.Part(root, $"Cube {x} {y} {z}", at + Vector3.up * (0.4f + (y + 0.5f) * cube), Vector3.one * cube);
                }
            Bake(root);
        }

        static IEnumerator ComeLoose(BakedBuilding building)
        {
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 30; i++) yield return null;
            foreach (var e in building.structure.elements.Where(e => e.name.StartsWith("Foot", System.StringComparison.Ordinal)).ToArray())
                building.Remove(building.transform.TransformPoint(e.bounds.center), 0.04f);
            for (int i = 0; i < 3; i++) yield return null;
        }

        static List<BakedBody> Parts(float heavier) => Object.FindObjectsByType<BakedBody>().Where(b => b.active && b.Mass > heavier).ToList();

        static int Holds(BakedBuilding building, BakedBody part) => part.pieces.Count + part.elements.Sum(m => building.structure.shapes[building.structure.elements[m].shape].pieces.Length);

        static float Top() => Object.FindObjectsByType<BakedBody>().Where(b => b.active).SelectMany(b => b.GetComponentsInChildren<Collider>()).Where(c => c.enabled).Select(c => c.bounds.max.y).DefaultIfEmpty(0f).Max();

        // Counts the joints that break in what falls: all of them, those soon after something landed, and those in what lay still.
        sealed class JointWatch
        {
            public int all, onLanding, atRest;
            readonly BakedBuilding building;
            Dictionary<BakedBody, (int use, Vector3 speed, int still)> before = new();
            bool[] broken;
            int[] rides;
            int landed = -1000;

            public JointWatch(BakedBuilding building)
            {
                this.building = building;
                rides = (int[])building.pieces.state.Clone();
                ForgetBroken();
            }

            public void ForgetBroken() => broken = (bool[])building.links.broken.Clone();

            public void Look(int step)
            {
                var parts = Parts(3000f);
                if (parts.Any(part => Before(part, out var was) && (part.rb.linearVelocity - was.speed).magnitude > 2f)) landed = step;
                for (int i = 0; i < broken.Length; i++)
                {
                    if (broken[i] || !building.links.broken[i]) continue;
                    broken[i] = true;
                    Count(rides[building.links.a[i]], step);
                }
                rides = (int[])building.pieces.state.Clone();
                before = parts.ToDictionary(part => part, part => (part.use, part.rb.linearVelocity, StillFor(part)));
            }

            // (What still stands is crushed under it: those are not joints of what falls.)
            void Count(int body, int step)
            {
                if (body < 0) return;
                all++;
                if (step - landed <= 25) onLanding++;
                if (before.TryGetValue(building.bodies.all[body], out var was) && was.still >= LongStill) atRest++;
            }

            int StillFor(BakedBody part)
            {
                bool still = part.frozen || (part.rb.linearVelocity.magnitude < 0.5f && part.rb.angularVelocity.magnitude < 0.5f);
                if (!still) return 0;
                return Before(part, out var was) ? was.still + 1 : 1;
            }

            // (A body is used again for another part.)
            bool Before(BakedBody part, out (int use, Vector3 speed, int still) was) => before.TryGetValue(part, out was) && was.use == part.use;
        }

        /// <summary>A tower that tips over breaks where it lands: half of all its joints that break do so within half a second of a landing, and none in what has lain still for 0.3 s.</summary>
        /// <param name="snapped">Whether it is struck half way up too, so that its top comes down by itself.</param>
        [UnityTest, Timeout(300000)]
        public IEnumerator ATowerThatTipsOverBreaksWhereItLands([Values(false, true)] bool snapped)
        {
            TestScene.WithGround();
            Chimney(24f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 60; i++) yield return null;
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            // Its foot is cut from one side, past its middle.
            for (int k = -2; k <= 2; k++) building.Remove(new Vector3(2.3f, 1.8f, k * 1.15f), 1.1f);
            for (int k = 0; k <= 3; k++) foreach (float z in new[] { -2.3f, 2.3f }) building.Remove(new Vector3(2.3f * (1f - k * 0.4f), 1.8f, z), 1f);
            var joints = new JointWatch(building);
            for (int step = 0; step < 900; step++)
            {
                if (snapped && step == 30) { building.Break(new Vector3(0f, 13f, 0f), 2.5f, Vector3.right * 4f); joints.ForgetBroken(); }
                yield return new WaitForFixedUpdate();
                joints.Look(step);
            }
            float biggest = Parts(0f).Select(b => b.Mass).DefaultIfEmpty(0f).Max();
            Debug.Log($"SHAPE rest, chimney, snapped {snapped}: {joints.all} joints, {joints.onLanding} on landing, {joints.atRest} at rest, biggest left {biggest / 1000f:0} t of {building.structure.totalMass / 1000f:0} t");
            Assert.That(building.StandingShare, Is.LessThan(0.2f), "it came down");
            Assert.That(joints.all, Is.GreaterThan(50));
            Assert.That(joints.onLanding, Is.GreaterThanOrEqualTo(joints.all / 2), "joints that broke within half a second of a landing, of " + joints.all);
            Assert.That(joints.atRest, Is.Zero, "joints that broke in what lay still");
            yield return new ExitPlayMode();
        }

        /// <summary>A thick block that is laid down flat stays whole, though it is higher than Propped Above.</summary>
        [UnityTest]
        public IEnumerator AThickBlockLaidFlatStaysWhole()
        {
            TestScene.WithGround();
            OnFeet(6, 3, 3, 2f);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            yield return ComeLoose(building);
            Assert.That(building.proppedAbove, Is.LessThan(4f));
            int holds = Holds(building, Parts(100000f).Single());
            for (int i = 0; i < 500; i++) yield return null;
            var part = Parts(100000f).Single();
            Assert.That(Holds(building, part), Is.EqualTo(holds), "it lost nothing");
            Assert.That(part.frozen, "it has settled");
            yield return new ExitPlayMode();
        }

        /// <summary>A part that leans on rubble does not stay, and does not burst: it gives way step by step. With burstAtRest it does burst, as it used to.</summary>
        /// <param name="bursts">The setting.</param>
        [UnityTest]
        public IEnumerator WhatLeansOnRubbleComesDownInSteps([Values(false, true)] bool bursts)
        {
            TestScene.WithGround();
            TestScene.Cube("Stop", new Vector3(-7.4f, 0.5f, 0f), new Vector3(2f, 1f, 8f));
            TestScene.Cube("Rubble", new Vector3(0.27f, 2.5f, 0f), new Vector3(3f, 5f, 8f));
            OnFeet(12, 2, 2, 1f);
            yield return new EnterPlayMode();
            var building = Object.FindAnyObjectByType<BakedBuilding>();
            building.burstAtRest = bursts;
            building.transform.position += Vector3.forward * 30f;
            Physics.SyncTransforms();
            yield return ComeLoose(building);
            var part = Parts(10000f).Single();
            // Laid against the heap at 45 degrees, its foot on the ground.
            var turn = Quaternion.Euler(0f, 0f, 45f);
            var middle = building.transform.InverseTransformPoint(part.rb.worldCenterOfMass);
            var at = new Vector3(-6.2f, 0.05f, 0f) + turn * new Vector3(6f, 1f, 0f);
            part.transform.SetPositionAndRotation(at - turn * middle, turn);
            part.rb.position = part.transform.position;
            part.rb.rotation = turn;
            part.rb.linearVelocity = part.rb.angularVelocity = Vector3.zero;
            // (Between two of its elements: a cube that is crushed also breaks inside.)
            int Whole() => Enumerable.Range(0, building.links.broken.Length).Count(i => !building.links.broken[i] && building.pieces.elementOf[building.links.a[i]] != building.pieces.elementOf[building.links.b[i]]);
            int joints = Whole(), before = joints, most = 0, first = -1, still = 0, times = 0;
            for (int step = 0; step < 700; step++)
            {
                bool rests = part.active && part.rb.linearVelocity.magnitude < 0.5f && part.rb.angularVelocity.magnitude < 0.5f;
                if (first < 0) still = rests ? still + 1 : 0;
                yield return new WaitForFixedUpdate();
                int now = Whole();
                if (now < before) { times++; if (first < 0) first = step; }
                most = Mathf.Max(most, before - now);
                before = now;
            }
            Debug.Log($"SHAPE rest, leaning, bursts {bursts}: {joints} joints, most in a step {most}, in {times} steps, the first at {first} after {still} steps at rest, left {string.Join(" ", Parts(500f).Select(b => (b.Mass / 1000f).ToString("0", System.Globalization.CultureInfo.InvariantCulture)))} t, top {Top():0.0} m");
            Assert.That(first, Is.GreaterThan(0), "it does not stay");
            if (bursts) Assert.That(most, Is.GreaterThan(joints / 3), "all at once");
            else
            {
                Assert.That(most, Is.LessThanOrEqualTo(joints / 3), "never more than a third of its joints in one step");
                Assert.That(times, Is.GreaterThan(1), "one after another");
                Assert.That(still, Is.LessThan(20), "no long pause before it");
            }
            yield return new ExitPlayMode();
        }
    }
}
