using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The bomb's fuse, and the random numbers of blasts and breaks: neither may depend on the frame rate or the game's own numbers.</summary>
    public class BombTests
    {
        [TearDown]
        public void OwnPace() => Time.captureDeltaTime = 0f;

        [UnityTest, Timeout(300000)]
        public IEnumerator ItGoesOffInTheSamePhysicsStepWhateverTheFrameRate()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            var bomb = new GameObject("Bomb").AddComponent<RuptureBomb>();
            bomb.transform.position = Vector3.up * 50f;
            bomb.delay = 0.5f;
            double lit = 0;
            int steps = 0;
            bomb.Exploded += (_, _) => steps = (int)System.Math.Round((Time.fixedTimeAsDouble - lit) / Time.fixedDeltaTime);
            var taken = new List<int>();
            foreach (float frame in new[] { 0.7f, 1.9f, 1.3f, 0.4f, 6f })
            {
                Time.captureDeltaTime = Time.fixedDeltaTime * frame;
                yield return TestScene.Frames(7);
                lit = Time.fixedTimeAsDouble;
                bomb.Explode();
                Assert.That(bomb.Burning, Is.True);
                yield return TestScene.Steps(40);
                Assert.That(bomb.Burning, Is.False);
                taken.Add(steps);
            }
            Assert.That(taken, Is.All.EqualTo(Mathf.RoundToInt(0.5f / Time.fixedDeltaTime)));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OneFuseGivesOneBlastAndSwitchedOffItIsOut()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            var bomb = new GameObject("Bomb").AddComponent<RuptureBomb>();
            bomb.transform.position = Vector3.up * 50f;
            bomb.delay = 0.2f;
            int blasts = 0;
            bomb.Exploded += (_, _) => blasts++;
            bomb.Explode();
            bomb.Explode();
            yield return TestScene.Seconds(0.6f);
            Assert.That(blasts, Is.EqualTo(1));
            bomb.Explode();
            bomb.enabled = false;
            yield return TestScene.Seconds(0.4f);
            bomb.enabled = true;
            yield return TestScene.Seconds(0.4f);
            Assert.That(blasts, Is.EqualTo(1), "switched off, its fuse is out");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheGamesOwnRandomNumbersAreLeftAlone()
        {
            TestScene.WithGround();
            yield return new EnterPlayMode();
            var dust = new GameObject("Dust").AddComponent<RuptureDust>();
            var versions = new[] { GameObject.CreatePrimitive(PrimitiveType.Cube), GameObject.CreatePrimitive(PrimitiveType.Sphere) };
            foreach (var version in versions) version.SetActive(false);
            var one = TestScene.Breakable(Vector3.up * 0.5f);
            one.brokenVersions.AddRange(versions);
            var other = TestScene.Breakable(new Vector3(1.5f, 0.5f, 0f));
            yield return TestScene.Frames(3);
            Random.InitState(77);
            float expected = Random.value;
            Random.InitState(77);
            RuptureBlast.At(new Vector3(0.7f, 1f, 0f), 8e6f, new BlastOptions { chaos = 1f });
            Assert.That(one.IsBroken && other.IsBroken, Is.True);
            Assert.That(dust.Emitted, Is.GreaterThan(0));
            Assert.That(Random.value, Is.EqualTo(expected));
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator InARuptureWorldTheChanceInABlastIsTheSameEveryRound()
        {
            TestScene.WithGround();
            new GameObject("World").AddComponent<RuptureWorld>();
            yield return new EnterPlayMode();
            yield return TestScene.Steps(3);
            var crate = TestScene.Cube("Crate", Vector3.up * 0.5f, Vector3.one).AddComponent<Rigidbody>();
            RuptureWorld.Adopt(crate.gameObject);
            var went = new List<Vector3>();
            for (int round = 0; round < 3; round++)
            {
                crate.isKinematic = true;
                crate.transform.SetPositionAndRotation(Vector3.up * 0.5f, Quaternion.identity);
                crate.isKinematic = false;
                crate.linearVelocity = crate.angularVelocity = Vector3.zero;
                RuptureWorld.Renew();
                yield return TestScene.Steps(2);
                // (Something else that comes by chance, more of it every round.)
                for (int i = 0; i < round; i++) Random.InitState(round * 31);
                RuptureBlast.At(new Vector3(-1f, 0.2f, 0f), 1e6f, new BlastOptions { chaos = 1f });
                yield return TestScene.Steps(30);
                went.Add(crate.position);
            }
            Assert.That((went[1] - went[0]).magnitude + (went[2] - went[0]).magnitude, Is.Zero);
            Assert.That(went[0].magnitude, Is.GreaterThan(0.6f), "it was thrown");
            yield return new ExitPlayMode();
        }
    }
}
