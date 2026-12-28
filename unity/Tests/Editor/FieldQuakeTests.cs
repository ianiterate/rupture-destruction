using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>Earthquakes: a field shakes the ground, every building answers at its own rate, and its own loads decide what comes down.</summary>
    public class FieldQuakeTests : FieldBuildingTests
    {
        static RuptureField Quake(float shake, float rate, System.Action<RuptureField> set = null) =>
            Field(Vector3.zero, 80f, f =>
            {
                (f.shake, f.shakeRate, f.lasts) = (shake, rate, 8f);
                set?.Invoke(f);
            });

        // (Of concrete, and with nothing uneven about it: what falls is then what its size says.)
        static void Block(string name, Vector3 at, int floors, bool strain = true)
        {
            Frame(name, at, strain, floors, "Concrete");
            var player = GameObject.Find(name).GetComponent<BakedBuilding>();
            (player.safety, player.uneven) = (3f, 0f);
        }

        // Notes in which step each of them first lost something, -1 if it did not.
        static IEnumerator Falls(int steps, int[] first, params BakedBuilding[] all)
        {
            System.Array.Fill(first, -1);
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
                for (int b = 0; b < all.Length; b++) if (first[b] < 0 && all[b].StandingShare < 0.999f) first[b] = i;
            }
        }

        /// <summary>A light one strains a building and leaves it as it was, a strong one brings it down.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AnEarthquakeBringsDownWhatCannotStandIt()
        {
            TestScene.WithGround();
            Block("House", Vector3.zero, 2);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var house = Find("House");
            yield return TestScene.Steps(30);
            Vector3 column = new(2f, 1.5f, 2f);
            float before = house.StrainAt(column), most = 0f;
            Quake(0.1f, 3.5f);
            for (int i = 0; i < 500; i++)
            {
                yield return new WaitForFixedUpdate();
                most = Mathf.Max(most, house.StrainAt(column));
            }

            Debug.Log($"SHAPE quake: strain {before:0.000}, at most {most:0.000}, after it {house.StrainAt(column):0.000}");
            Assert.That(house.StandingShare, Is.EqualTo(1f).Within(1e-4f), "it stands");
            Assert.That(most, Is.InRange(before * 1.5f, 1f), "but it was strained");
            Assert.That(house.StrainAt(column), Is.EqualTo(before).Within(before * 0.05f), "and is no more");
            Quake(0.45f, 3.5f);
            yield return TestScene.Steps(600);
            Assert.That(house.StandingShare, Is.LessThan(0.2f));
            yield return new ExitPlayMode();
        }

        /// <summary>Slow shaking brings down a tall building and leaves a low one, quick shaking the other way round.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ABuildingAnswersAtItsOwnRate([Values(false, true)] bool quick)
        {
            TestScene.WithGround();
            Block("Low", new Vector3(-25f, 0f, 0f), 2);
            Block("Tall", new Vector3(25f, 0f, 0f), 12);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Steps(20);
            if (quick) Quake(0.35f, 4.5f);
            else Quake(0.2f, 1.3f);
            var first = new int[2];
            yield return Falls(420, first, Find("Low"), Find("Tall"));
            Debug.Log($"SHAPE quake {(quick ? "quick" : "slow")}: the low one goes in step {first[0]}, the tall one in step {first[1]}");
            Assert.That(first[quick ? 0 : 1], Is.GreaterThanOrEqualTo(0));
            Assert.That(first[quick ? 1 : 0], Is.EqualTo(-1));
            yield return new ExitPlayMode();
        }

        /// <summary>It is the same every time: put back, the building gives way in the same steps.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheSameEarthquakeBringsTheSameDown()
        {
            TestScene.WithGround();
            Block("House", Vector3.zero, 4);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var house = Find("House");
            var quake = Quake(0.3f, 2f, f => f.fromStart = false);
            var rounds = new List<string>();
            for (int round = 0; round < 2; round++)
            {
                quake.Stop();       // (or what is put back is shaken by the end of the last one already)
                BakedBuilding.RestoreAll();
                yield return TestScene.Steps(20);
                quake.Fire();
                var went = new StringBuilder();
                for (int i = 0, stood = house.StandingPieces; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (house.StandingPieces != stood) went.Append(i).Append(": ").Append(house.StandingPieces).Append(' ');
                    stood = house.StandingPieces;
                    // (Once the first storey lies on the ground its rubble pushes too, and rubble lies a little otherwise each time.)
                    if (house.StandingShare < 0.7f) break;
                }

                rounds.Add(went.ToString());
            }

            Debug.Log($"SHAPE quake twice: {rounds[0]}");
            Assert.That(rounds[0], Is.Not.Empty);
            Assert.That(rounds[1], Is.EqualTo(rounds[0]));
            yield return new ExitPlayMode();
        }

        /// <summary>As a wave it reaches one building after the other.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AnEarthquakeTravels()
        {
            TestScene.WithGround();
            Block("Near", new Vector3(10f, 0f, 0f), 4);
            Block("Far", new Vector3(60f, 0f, 0f), 4);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Steps(20);
            Quake(0.45f, 2f, f => (f.waveSpeed, f.waveLength) = (40f, 0f));
            var first = new int[2];
            yield return Falls(400, first, Find("Near"), Find("Far"));
            Assert.That(first[0], Is.GreaterThanOrEqualTo(0));
            Assert.That(first[1] - first[0], Is.EqualTo(50f / 40f / Time.fixedDeltaTime).Within(3f), "50 m at 40 m/s later");
            yield return new ExitPlayMode();
        }

        /// <summary>What is loose slides when it is shaken harder than it holds on to the ground. A game can ask how the ground goes.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator LooseThingsSlideInAnEarthquake()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var slid = new List<float>();
            foreach (float shake in new[] { 0.3f, 0.9f })
            {
                var box = TestScene.Cube("Box", new Vector3(0f, 0.5f, 0f), Vector3.one).AddComponent<Rigidbody>();
                box.mass = 100f;
                box.GetComponent<Collider>().material = new PhysicsMaterial { staticFriction = 0.5f, dynamicFriction = 0.5f, frictionCombine = PhysicsMaterialCombine.Minimum };
                yield return TestScene.Steps(50);
                var quake = Quake(shake, 1.5f);
                float far = 0f, most = 0f;
                for (int i = 0; i < 380; i++)
                {
                    yield return new WaitForFixedUpdate();
                    far = Mathf.Max(far, new Vector2(box.position.x, box.position.z).magnitude);
                    most = Mathf.Max(most, RuptureField.ShakingAt(Vector3.zero).magnitude);
                }

                Assert.That(most, Is.InRange(shake * 9.8f * 0.85f, shake * 9.82f), "as hard as it was told");
                yield return TestScene.Steps(60);
                Assert.That(RuptureField.ShakingAt(Vector3.zero), Is.EqualTo(Vector3.zero), "and then still");
                Object.Destroy(box.gameObject);
                Object.Destroy(quake.gameObject);
                slid.Add(far);
            }

            Debug.Log($"SHAPE quake slides a box {slid[0]:0.000} m and {slid[1]:0.000} m");
            Assert.That(slid[0], Is.LessThan(0.02f));
            Assert.That(slid[1], Is.GreaterThan(0.05f));
            yield return new ExitPlayMode();
        }

        /// <summary>Without its loads being followed only what tips over goes: a frame as wide as it is tall stands.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WithoutStrainOnlyWhatTipsOverFalls()
        {
            TestScene.WithGround();
            Block("Low", new Vector3(-25f, 0f, 0f), 1, false);
            Block("Tall", new Vector3(25f, 0f, 0f), 12, false);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return TestScene.Steps(20);
            Quake(0.6f, 1.3f);
            var first = new int[2];
            yield return Falls(450, first, Find("Low"), Find("Tall"));
            Assert.That(first[0], Is.EqualTo(-1));
            Assert.That(first[1], Is.GreaterThanOrEqualTo(0));
            yield return new ExitPlayMode();
        }
    }
}
