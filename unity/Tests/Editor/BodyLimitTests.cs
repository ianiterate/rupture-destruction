using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The limit on moving parts: buildings come down inside it, it can be set in the Inspector, and it can follow the frame time.</summary>
    public class BodyLimitTests
    {
        const string Asset = "Assets/RuptureBodyLimitTest_Baked.asset";

        [TearDown]
        public void PutBack()
        {
            Time.captureDeltaTime = 0f;
            BakedBuilding.MaxBodies = BakedBuilding.MaxSettled = -1;
            AssetDatabase.DeleteAsset(Asset);
        }

        static RuptureManager Stage(int buildings)
        {
            TestScene.WithGround(400f, 400f);
            var tower = SampleTower.Create(Vector3.zero, 8);
            BreakableBuildingBaker.Bake(tower, Asset);
            for (int i = 1; i < buildings; i++) Object.Instantiate(tower.gameObject, Vector3.right * (i * 45f), Quaternion.identity);
            return new GameObject("Manager").AddComponent<RuptureManager>();
        }

        // A frame that takes at least so long, ms: the limit follows real time.
        static void SlowFrame(int ms) => System.Threading.SpinWait.SpinUntil(() => false, ms);

        // Loose parts that move now: all, and those small enough that the limit is for them.
        static (int all, int small) Moving()
        {
            var moving = Object.FindObjectsByType<BakedBody>().Where(b => b.active && !b.frozen).ToArray();
            return (moving.Length, moving.Count(b => !b.Large));
        }

        // The limit goes by a list of what each part weighs, not by the parts themselves.
        static void AssertWeightsAreKnown()
        {
            foreach (var building in BakedBuilding.All)
                foreach (var b in building.bodies.all)
                    Assert.That(building.bodies.weights[b.id], Is.EqualTo(b.active ? b.rb.mass : float.PositiveInfinity), "one that waits is never the lightest");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ThreeBuildingsFallOneAfterTheOtherInsideALimitOf300([Values(300, 100000)] int limit)
        {
            var manager = Stage(3);
            manager.maxBodies = manager.maxBodiesWebAndPhones = limit;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 20; i++) yield return null;
            int most = 0, mostSmall = 0, stepped = 0;
            var stepDone = new WaitForFixedUpdate();
            for (int i = 0; i < 3; i++)
            {
                BakedBuilding.All[i].Collapse(1f, 2f);
                for (int step = 0; step < (i < 2 ? 100 : 500); step++, stepped++)
                {
                    yield return stepDone;
                    var (all, small) = Moving();
                    Assert.That(all, Is.EqualTo(BakedBuilding.ActiveBodies), "the count is right");
                    if (step % 10 == 0) AssertWeightsAreKnown();
                    most = Mathf.Max(most, all);
                    mostSmall = Mathf.Max(mostSmall, small);
                    if (all > limit) Assert.That(small, Is.Zero, $"step {stepped}: past the limit only the large parts move ({all} move)");
                }
            }

            string standing = string.Join(" ", BakedBuilding.All.Select(b => b.StandingShare.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)));
            Debug.Log($"SHAPE limit {limit}: most moving {most}, small {mostSmall}, standing {standing}");
            if (limit == 300) Assert.That(mostSmall, Is.InRange(250, 300), "it was reached and kept");
            else Assert.That(most, Is.GreaterThan(400), "without a limit far more would move, so the limit is what kept it");
            foreach (var b in BakedBuilding.All) Assert.That(b.StandingShare, Is.LessThan(0.15f), $"{b.name} came down ({standing})");
            yield return new ExitPlayMode();
        }

        [Test]
        public void TheManagersNumbersCountUntilAScriptSetsItsOwn()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var manager = new GameObject("Manager").AddComponent<RuptureManager>();
            Assert.That(manager.maxBodies, Is.EqualTo(1200));
            Assert.That(manager.maxBodiesWebAndPhones, Is.EqualTo(300));
            Assert.That(manager.maxSettled, Is.EqualTo(1500));
            manager.maxBodies = manager.maxBodiesWebAndPhones = 250;
            manager.maxSettled = 70;
            Assert.That(BakedBuilding.MaxBodies, Is.EqualTo(250));
            Assert.That(BakedBuilding.MaxSettled, Is.EqualTo(70));
            BakedBuilding.MaxBodies = 90;
            BakedBuilding.MaxSettled = 0;
            Assert.That(BakedBuilding.MaxBodies, Is.EqualTo(90));
            Assert.That(BakedBuilding.MaxSettled, Is.Zero, "0 is a number too");
            BakedBuilding.MaxBodies = BakedBuilding.MaxSettled = -1;
            Assert.That(BakedBuilding.MaxBodies, Is.EqualTo(250), "-1 hands it back");
        }

        const float Slow = 0.04f, Fast = 0.0167f;      // s: 25 and 60 frames a second

        static readonly BodyThrottle.Aim At60 = new() { fewest = 100, most = 1200, physicsMs = 6f, frameMs = 16.7f };

        static readonly BodyThrottle.Aim Of300 = new() { fewest = 100, most = 300, physicsMs = 6f, frameMs = 16.7f };

        static BodyThrottle Throttle(int most)
        {
            var throttle = new BodyThrottle();
            throttle.Begin(most);
            return throttle;
        }

        static void Play(BodyThrottle throttle, BodyThrottle.Aim aim, float seconds, float frame, int moving, float physicsMs = 1f, int settled = 0)
        {
            for (float t = 0f; t < seconds; t += frame) throttle.Frame(new BodyThrottle.Load { physicsMs = physicsMs, steps = 1, seconds = frame, moving = moving, settled = settled }, aim);
        }

        [Test]
        public void TheLimitGoesDownInStepsAndSlowlyUpAgain()
        {
            var throttle = Throttle(1200);
            void Look(float ms, int moving)
            {
                for (int i = 0; i < 20; i++) throttle.Frame(new BodyThrottle.Load { physicsMs = ms, steps = 1, seconds = 0.0125f, moving = moving }, At60);
            }

            Look(9f, 50);
            Assert.That(throttle.Limit, Is.EqualTo(1200), "with hardly anything moving, the parts are not what is slow");
            Look(9f, 500);
            Assert.That(throttle.Limit, Is.EqualTo(400), "a fifth less than what moves");
            Look(5f, 400);
            Assert.That(throttle.Limit, Is.EqualTo(400), "near the share it stays");
            for (int i = 0; i < 20; i++) Look(9f, 400);
            Assert.That(throttle.Limit, Is.EqualTo(100), "never under the lowest");
            Look(1f, 10);
            Assert.That(throttle.Limit, Is.InRange(101, 150), "up again, but slowly");
            for (int i = 0; i < 60; i++) Look(1f, 10);
            Assert.That(throttle.Limit, Is.EqualTo(1200), "and all the way");
            for (int i = 0; i < 100; i++) throttle.Frame(new BodyThrottle.Load { seconds = 0.0125f, moving = 500 }, At60);
            Assert.That(throttle.Limit, Is.EqualTo(1200), "frames without a physics step say nothing of the physics");
        }

        [Test]
        public void TheLimitFollowsTheWholeFrameWhenThePhysicsIsNotWhatIsSlow()
        {
            var throttle = Throttle(300);
            Play(throttle, Of300, 5f, Slow, 0);
            Assert.That(throttle.Limit, Is.EqualTo(300), "with nothing loose, long frames are not the parts' doing");
            Play(throttle, Of300, 0.7f, Slow, 300);
            Assert.That(throttle.Limit, Is.EqualTo(300), "not at the first look");
            Play(throttle, Of300, 3f, Slow, 300);
            Assert.That(throttle.Limit, Is.EqualTo(100), "then down, all the way within a few seconds");
            Assert.That(throttle.FrameMs, Is.EqualTo(40f).Within(0.5f));
            Assert.That(throttle.PhysicsMs, Is.EqualTo(1f).Within(0.01f));
            Play(throttle, Of300, 2.5f, Fast, 80);
            Assert.That(throttle.Limit, Is.EqualTo(100), "it waits before it goes up");
            Play(throttle, Of300, 16f, Fast, 80);
            Assert.That(throttle.Limit, Is.EqualTo(300), "and goes back up all the way where there is time");
        }

        [Test]
        public void OneLongFrameDoesNotMoveTheLimit()
        {
            var throttle = Throttle(300);
            for (int i = 0; i < 20; i++)
            {
                Play(throttle, Of300, 1f, Fast, 300);
                throttle.Frame(new BodyThrottle.Load { physicsMs = 1f, steps = 1, seconds = i % 2 == 0 ? 0.3f : 5f, moving = 300 }, Of300);
            }

            Assert.That(throttle.Limit, Is.EqualTo(300));
        }

        // A computer that can draw 200 moving parts in time and no more: the limit must find that, not swing about it.
        [Test]
        public void TheLimitDoesNotGoUpAndDownInTurns()
        {
            var throttle = Throttle(300);
            int turns = 0, was = 300;
            bool down = true;
            for (float t = 0f; t < 60f;)
            {
                float frame = throttle.Limit > 200 ? 0.025f : Fast;
                Play(throttle, Of300, frame, frame, throttle.Limit);
                t += frame;
                if (throttle.Limit != was && throttle.Limit < was != down) { down = !down; turns++; }
                was = throttle.Limit;
            }

            Assert.That(turns, Is.LessThanOrEqualTo(8), "in a minute that never lets up");
        }

        [Test]
        public void RubbleIsMergedSoonerOnlyOnceTheLimitCannotHelpAnyMore()
        {
            var throttle = Throttle(300);
            Play(throttle, Of300, 1.2f, Slow, 300);
            Assert.That(throttle.Limit, Is.InRange(101, 299));
            Assert.That(throttle.AtTheEnd, Is.False, "there is room to go down yet");
            Play(throttle, Of300, 4f, Slow, 100);
            Assert.That(throttle.AtTheEnd, Is.True, "at the lowest, and still too long");
            Play(throttle, Of300, 1f, Fast, 100);
            Assert.That(throttle.AtTheEnd, Is.True, "not given up at the first good moment");
            Play(throttle, Of300, 6f, Fast, 100);
            Assert.That(throttle.AtTheEnd, Is.False);
            Play(throttle, Of300, 2f, Slow, 5, settled: 200);
            Assert.That(throttle.AtTheEnd, Is.True, "with hardly anything moving, what lies there is what is left");
            Play(throttle, Of300, 0.1f, Slow, 0);
            Assert.That(throttle.AtTheEnd, Is.False, "and with nothing left there is nothing to merge");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AMovingLimitLeavesWhatMovesAlone([Values(false, true)] bool world)
        {
            var manager = Stage(2);
            manager.maxBodies = manager.maxBodiesWebAndPhones = 1000;
            manager.adaptBodies = true;
            manager.fewestBodies = 60;
            manager.frameRateToKeep = 1f;   // (all the time there is, for now)
            if (world) new GameObject("World").AddComponent<RuptureWorld>();
            yield return new EnterPlayMode();
            manager = RuptureManager.Instance;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            for (int i = 0; i < 20; i++) yield return null;
            BakedBuilding.All[0].Collapse(1f, 1f);
            for (int i = 0; i < 300 && BakedBuilding.ActiveBodies < 200; i++) yield return null;
            Assert.That(BakedBuilding.ActiveBodies, Is.GreaterThanOrEqualTo(200));
            Assert.That(RuptureManager.BodyLimit, Is.EqualTo(1000), "there is time enough");
            var before = Object.FindObjectsByType<BakedBody>().Where(b => b.active && !b.frozen && !b.Large && b.pieces.Count == 1).Select(b => (b, b.use)).ToArray();
            manager.frameRateToKeep = 1e6f;   // no computer keeps this
            float until = Time.realtimeSinceStartup + 20f;
            int frames = 0;
            while (RuptureManager.BodyLimit > 200 && ++frames < 40 && Time.realtimeSinceStartup < until) { SlowFrame(20); yield return null; }
            Debug.Log($"SHAPE world {world}: limit {RuptureManager.BodyLimit}, moving {BakedBuilding.ActiveBodies}, physics {manager.PhysicsMs:0.00} ms, after {frames} frames");
            if (world) Assert.That(RuptureManager.BodyLimit, Is.EqualTo(1000), "rounds that must be the same do not listen to the clock");
            else
            {
                Assert.That(manager.PhysicsMs, Is.GreaterThan(0f), "the steps are timed");
                Assert.That(RuptureManager.LooseDraws, Is.GreaterThan(0), "loose parts are drawn");
                Assert.That(RuptureManager.BodyLimit, Is.LessThan(1000), "it went down");
                Assert.That(BakedBuilding.ActiveBodies, Is.GreaterThan(RuptureManager.BodyLimit), "what moves was not taken away for it");
                Assert.That(before.Count(x => x.b.active && x.b.use == x.use), Is.GreaterThan(before.Length * 0.9f), "the same pieces go on");
                BakedBuilding.All[1].Collapse(1f, 1f);
                for (int i = 0; i < 500; i++) { SlowFrame(2); yield return null; }
                Assert.That(BakedBuilding.All[1].StandingShare, Is.LessThan(0.15f), "a building still comes down");
                Assert.That(manager.FrameMs, Is.GreaterThan(1f), "the frames are timed too");
                manager.frameRateToKeep = 1f;
                int low = RuptureManager.BodyLimit;
                for (int i = 0; i < 400 && RuptureManager.BodyLimit <= low; i++) { SlowFrame(20); yield return null; }
                Assert.That(RuptureManager.BodyLimit, Is.GreaterThan(low), "and up again when there is time");
            }

            yield return new ExitPlayMode();
        }
    }
}
