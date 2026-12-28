using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>
    /// Rupture's parts have a fixed turn in every physics step. So with a Rupture World, a round with a projectile and several
    /// buildings is the same in every step, at an uneven frame rate and wherever the player looks.
    /// </summary>
    public class TurnTests : BakingTests
    {
        const int Steps = 700;

        [TearDown]
        public void LeaveTheLimitToTheManager() => BakedBuilding.MaxSettled = -1;

        static void Level(int towers)
        {
            TestScene.WithGround();
            for (int i = 0; i < towers; i++)
            {
                var tower = SampleTower.Create(new Vector3(10f + i * 26f, 0f, 0f), 6);
                tower.name = "Tower " + i;
                var player = tower.GetComponent<BakedBuilding>();
                player.strain = true;
                player.safety = 1.6f;
                player.tippingMargin = 0.4f;
                Bake(tower);
            }
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.position = new Vector3(-30f, 5f, 2.2f);
            ball.transform.localScale = Vector3.one * 2.5f;
            var body = ball.AddComponent<Rigidbody>();
            body.mass = 12000f;
            body.isKinematic = true;
            ball.AddComponent<RuptureProjectile>();
            new GameObject("World").AddComponent<RuptureWorld>();
        }

        // A wind, a whirlwind and an activator. (None of them moves the ball.)
        static void StirTheAir()
        {
            var wind = new GameObject("Wind").AddComponent<RuptureWind>();
            wind.size = new Vector3(80f, 40f, 40f);
            wind.heaviest = 5000f;
            var vortex = new GameObject("Vortex").AddComponent<RuptureVortex>();
            vortex.heaviest = 5000f;
            vortex.transform.position = new Vector3(20f, 0f, 0f);
            var activator = new GameObject("Activator").AddComponent<RuptureActivator>();
            activator.transform.position = new Vector3(36f, 2f, 0f);
            activator.radius = 3f;
            activator.delay = 2f;
        }

        // Plays rounds one after another, at the end of every physics step whatever the frame rate: a wait, what begins a round,
        // and then a checksum of all there is after each of its steps.
        sealed class Rounds
        {
            public readonly List<uint>[] sums;
            readonly int steps;
            readonly Rigidbody ball;
            readonly System.Func<int, int> wait;
            readonly System.Action begin;
            int round, step;

            public Rounds(int count, int steps, Rigidbody ball, System.Func<int, int> wait, System.Action begin)
            {
                sums = new List<uint>[count];
                (this.steps, this.ball, this.wait, this.begin) = (steps, ball, wait, begin);
                step = -wait(0);
                AddToSteps(AfterStep);
            }

            public bool Done => round >= sums.Length;

            void AfterStep()
            {
                if (Done) return;
                if (step == 0) { sums[round] = new List<uint>(); begin(); }
                else if (step > 0) sums[round].Add(Checksum(ball));
                if (++step > steps) step = -wait(++round);
            }

            // The first step in which a round is not what the first one was, or -1.
            public int FirstDifference(int other)
            {
                Assert.That(sums[other].Count, Is.EqualTo(sums[0].Count));
                for (int s = 0; s < sums[0].Count; s++) if (sums[other][s] != sums[0][s]) return s;
                return -1;
            }

            static void AddToSteps(PlayerLoopSystem.UpdateFunction what)
            {
                var loop = PlayerLoop.GetCurrentPlayerLoop();
                for (int i = 0; i < loop.subSystemList.Length; i++)
                {
                    if (loop.subSystemList[i].type != typeof(UnityEngine.PlayerLoop.FixedUpdate)) continue;
                    loop.subSystemList[i].subSystemList = new List<PlayerLoopSystem>(loop.subSystemList[i].subSystemList) { new() { type = typeof(TurnTests), updateDelegate = what } }.ToArray();
                }
                PlayerLoop.SetPlayerLoop(loop);
            }

            // Standing pieces, and where every loose part and the ball are and how fast they go, to the last bit.
            static uint Checksum(Rigidbody ball)
            {
                uint sum = 2166136261;
                void Add(int bits) => sum = (sum ^ (uint)bits) * 16777619;
                void Body(Rigidbody body)
                {
                    Vector3 p = body.position, v = body.linearVelocity;
                    Quaternion q = body.rotation;
                    foreach (float f in new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, v.x, v.y, v.z }) Add(System.BitConverter.SingleToInt32Bits(f));
                }
                var parts = new List<BakedBody>(Object.FindObjectsByType<BakedBody>());
                parts.Sort((a, b) => a.building == b.building ? a.id.CompareTo(b.id) : string.CompareOrdinal(a.building.name, b.building.name));
                foreach (var building in BakedBuilding.All) Add(building.StandingPieces);
                foreach (var part in parts) if (part.active) Body(part.rb);
                Body(ball);
                return sum;
            }
        }

        /// <summary>
        /// Rounds of a projectile and two towers: the same standing pieces, and every body in the same place, in every step
        /// of all of them. Once with wind, a whirlwind and an activator, and once with so few settled parts allowed that some must go.
        /// </summary>
        /// <param name="air">With a wind, a whirlwind and an activator.</param>
        /// <param name="settled">The most settled parts that may lie about.</param>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryStepOfEveryRoundIsTheSame([Values(false, true)] bool air, [Values(1500, 120)] int settled)
        {
            Level(2);
            if (air) StirTheAir();

            yield return new EnterPlayMode();
            BakedBuilding.MaxSettled = settled;
            for (int i = 0; i < 40; i++) yield return null;
            var ball = GameObject.Find("Ball").GetComponent<Rigidbody>();
            bool clocksBack = true;
            // (Parts that sink away moved piles elsewhere in most rounds, not in all: enough of them to be sure.)
            var rounds = new Rounds(settled < 1000 ? 6 : 3, Steps, ball, round => 20 + round * 13, () =>
            {
                // The start of a round, as a game does it: the projectile back, the level back, and away.
                ball.isKinematic = true;
                ball.transform.SetPositionAndRotation(new Vector3(-6f, 5f, 2.2f), Quaternion.identity);
                BakedBuilding.RestoreAll();
                foreach (var building in BakedBuilding.All) clocksBack &= building.Clock <= 0f;
                ball.isKinematic = false;
                ball.angularVelocity = Vector3.zero;
                ball.linearVelocity = Vector3.zero;
                ball.AddForce(Vector3.right * 40f, ForceMode.VelocityChange);
            });
            var dice = new System.Random(5);
            var view = Camera.main.transform;
            while (!rounds.Done)
            {
                Time.captureDeltaTime = 0.004f + 0.05f * (float)dice.NextDouble();
                view.SetPositionAndRotation(new Vector3(dice.Next(-30, 60), 8f, dice.Next(-30, 30)), Quaternion.Euler(10f, dice.Next(360), 0f));
                yield return null;
            }
            PlayerLoop.SetPlayerLoop(PlayerLoop.GetDefaultPlayerLoop());

            Assert.That(clocksBack, "a level put back has forgotten every blow and push");
            Assert.That(BakedBuilding.All[0].StandingShare, Is.LessThan(0.7f), "the tower came down");
            for (int r = 1; r < rounds.sums.Length; r++)
            {
                int differs = rounds.FirstDifference(r);
                Debug.Log($"SHAPE turns, air {air}, settled {settled}, round {r + 1}: first step that differs {differs}");
                Assert.That(differs, Is.EqualTo(-1), $"round {r + 1} is the first one, step for step");
            }
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// A blow in the very step in which the loads of the whole building begin to be worked out counts in the step it would
        /// count in later, however fast the computer is: the first round of a level is the same as the second.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ABlowAtOnceIsTheSameAsOneLater()
        {
            Level(1);
            Object.FindAnyObjectByType<BakedBuilding>().strain = false;
            yield return new EnterPlayMode();
            for (int i = 0; i < 40; i++) yield return null;
            var tower = BakedBuilding.All[0];
            var ball = GameObject.Find("Ball").GetComponent<Rigidbody>();
            var rounds = new Rounds(2, 300, ball, _ => 0, () =>
            {
                BakedBuilding.RestoreAll();
                // (In the first round it begins to work out its loads in the next step.)
                tower.strain = true;
                foreach (var e in tower.structure.elements)
                    if (e.name != "Column 1 1 0" && System.Text.RegularExpressions.Regex.IsMatch(e.name, "^Column 1 [0-9]+ [01]$"))
                        tower.Remove(tower.transform.TransformPoint(e.bounds.center), 1.1f);
            });
            Time.captureDeltaTime = 0.1f;
            while (!rounds.Done) yield return null;
            PlayerLoop.SetPlayerLoop(PlayerLoop.GetDefaultPlayerLoop());

            Assert.That(tower.StandingShare, Is.LessThan(0.9f), "its loads brought more of it down than was taken away");
            int differs = rounds.FirstDifference(1);
            Debug.Log($"SHAPE a blow at once: first step that differs {differs}, standing {tower.StandingShare:0.00}");
            Assert.That(differs, Is.EqualTo(-1), "the second round is the first one, step for step");
            yield return new ExitPlayMode();
        }

        /// <summary>A rubble part that has to go sinks out of sight, seen from where it is drawn, and is gone.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatHasToGoSinksAway()
        {
            Level(1);
            yield return new EnterPlayMode();
            for (int i = 0; i < 40; i++) yield return null;
            Time.captureDeltaTime = 0.013f;
            var tower = BakedBuilding.All[0];
            tower.Collapse(1f, 1f);
            var from = new Dictionary<(BakedBody, int), float>();
            var now = new Dictionary<(BakedBody, int), float>();
            for (float until = Time.time + 25f; Time.time < until;)
            {
                yield return null;
                if (BakedBuilding.FrozenBodies > 30) BakedBuilding.MaxSettled = 20;
                foreach (var part in tower.bodies.all)
                {
                    if (!part.active || !part.IsLeaving) continue;
                    var key = (part, part.use);
                    float y = part.transform.position.y;
                    from.TryAdd(key, part.sinkStart.y);
                    if (now.TryGetValue(key, out float was)) Assert.That(y, Is.LessThanOrEqualTo(was + 1e-3f), "it only goes down");
                    now[key] = y;
                    Assert.That(part.frozen, "it does not fall, it is let down");
                    Assert.That((part.rb.position - part.transform.position).magnitude, Is.LessThan(2f * Time.fixedDeltaTime / BakedBuilding.SinkTime * (part.radius * 2f + 0.3f) + 0.01f), "the body goes along, within two steps");
                }
            }
            int gone = 0;
            float most = 0f;
            foreach (var (key, y) in now)
            {
                if (key.Item1.active && key.Item1.use == key.Item2) continue;
                gone++;
                most = Mathf.Max(most, from[key] - y);
                Assert.That(from[key] - y, Is.GreaterThan(0.3f), "it went under before it was taken away");
            }
            Debug.Log($"SHAPE sunk {gone} parts, the deepest by {most:0.00} m");
            Assert.That(gone, Is.GreaterThan(5));
            yield return new ExitPlayMode();
        }

        /// <summary>A smoothed body that the game moves by its transform is where it was put, in every state, with and without a level put back.</summary>
        /// <param name="kinematic">Whether the body is kinematic while it is moved.</param>
        /// <param name="back">Whether the level is put back in the same frame.</param>
        [UnityTest]
        public IEnumerator WhatTheGameMovesIsWhereItWasPut([Values(false, true)] bool kinematic, [Values(false, true)] bool back)
        {
            Level(0);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime * 0.7f;
            var ball = GameObject.Find("Ball").GetComponent<Rigidbody>();
            ball.useGravity = false;
            ball.isKinematic = kinematic;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
                var at = new Vector3(5f * i, 8f, 0f);
                ball.transform.position = at;
                if (back) RuptureWorld.Renew();
                yield return new WaitForFixedUpdate();
                Assert.That((ball.position - at).magnitude, Is.LessThan(0.01f), $"move {i}");
            }
            yield return new ExitPlayMode();
        }

        /// <summary>Buildings have their turns in the order they stand in the scene, also after one was switched off and on.</summary>
        [UnityTest]
        public IEnumerator BuildingsKeepTheirPlace()
        {
            Level(3);
            GameObject.Find("Tower 2").transform.SetAsFirstSibling();
            yield return new EnterPlayMode();
            for (int i = 0; i < 40; i++) yield return null;
            Assert.That(Names(), Is.EqualTo("Tower 2, Tower 0, Tower 1"));
            var first = BakedBuilding.All[0].gameObject;
            first.SetActive(false);
            yield return new WaitForFixedUpdate();
            Assert.That(Names(), Is.EqualTo("Tower 0, Tower 1"));
            first.SetActive(true);
            yield return new WaitForFixedUpdate();
            Assert.That(Names(), Is.EqualTo("Tower 2, Tower 0, Tower 1"));
            yield return new ExitPlayMode();
        }

        static string Names()
        {
            var names = new List<string>();
            foreach (var building in BakedBuilding.All) names.Add(building.name);
            return string.Join(", ", names);
        }
    }
}
