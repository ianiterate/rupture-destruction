using System.Collections;
using System.IO;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The benchmark of whole collapses: one run for each chunk setting, the same work each time it is played.</summary>
    public class BuildingBenchmarkTests
    {
        const string Asset = "Assets/RuptureBenchmarkTest_Baked.asset";

        static string ReportFile => Path.Combine(Application.temporaryCachePath, "rupture-building-benchmark-test.txt");

        [TearDown]
        public void RemoveFiles()
        {
            File.Delete(ReportFile);
            File.Delete(Path.ChangeExtension(ReportFile, ".csv"));
            AssetDatabase.DeleteAsset(Asset);
        }

        [UnityTest]
        public IEnumerator ABuildingIsBroughtDownOnceForEachChunkSettingAndTwoPlaysCompare()
        {
            File.Delete(Path.ChangeExtension(ReportFile, ".csv"));
            for (int play = 0; play < 2; play++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BreakableBuildingBaker.Bake(SampleTower.Create(Vector3.zero, 3, 2, 2), Asset);
                yield return new EnterPlayMode();
                var tower = Object.FindAnyObjectByType<BakedBuilding>();
                // (The second play begins at another moment, as it does on a computer that is busy with something else.)
                tower.gameObject.SetActive(false);
                for (float begin = Time.time + play * 1.37f; Time.time < begin;) yield return null;
                tower.gameObject.SetActive(true);
                var benchmark = RuptureBenchmark.Run(tower);
                benchmark.buildingCounts = new[] { 1 };
                benchmark.rubble = new[] { new BenchmarkRubble(1f, 0f), new BenchmarkRubble(1f, 1f), new BenchmarkRubble(2.5f, 1f) };
                benchmark.seconds = 4f;
                benchmark.standBy = 1;
                int most = 0;
                benchmark.reportFile = ReportFile;
                float until = Time.realtimeSinceStartup + 120f;
                while (benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until)
                {
                    most = Mathf.Max(most, BakedBuilding.All.Count);
                    yield return null;
                }
                Assert.That(benchmark.Report, Is.Not.Empty, "the benchmark ends");

                Assert.That(most, Is.EqualTo(2), "one that falls and one that stands beside it");

                var runs = benchmark.Results;
                foreach (var r in runs) Debug.Log($"SHAPE play {play} size {r.chunkSize} amount {r.chunkAmount} debris {r.debris} moving {r.movingAtEnd} checksum {r.checksum:x8}");
                Assert.That(runs.Count, Is.EqualTo(3), "one run for each chunk setting");
                Assert.That(runs[0].debris, Is.Zero, "no chunks when none are asked for");
                Assert.That(runs[1].debris, Is.GreaterThan(20), "the usual chunks");
                Assert.That(runs[2].debris, Is.GreaterThan(0).And.LessThan(runs[1].debris), "big chunks are fewer");
                Assert.That(runs[2].chunkSize, Is.EqualTo(2.5f));
                foreach (var r in runs) Assert.That(r.meanMs, Is.GreaterThan(0f));
                if (play == 0) Assert.That(benchmark.Comparison, Is.Empty);
                else Assert.That(benchmark.Comparison, Does.Contain("  yes").And.Not.Contain("  NO"), "played afresh, every run does the work it did before");

                yield return null;
                Assert.That(tower.gameObject.activeSelf, "the building it copied stands again");
                Assert.That(tower.StandingPieces, Is.EqualTo(tower.PieceCount), "and is whole");
                Assert.That(BakedBuilding.All.Count, Is.EqualTo(1), "the copies are gone");
                Assert.That(RuptureDebris.Active, Is.Zero, "and so is their rubble");
                yield return new ExitPlayMode();
            }
        }

        /// <summary>
        /// Two benchmarks in one play end alike, whatever lay in the physics before, and leave the level as they found it. One
        /// that is stopped half way does too.
        /// </summary>
        [UnityTest]
        public IEnumerator ASecondBenchmarkInOnePlayDoesTheSameWork()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BreakableBuildingBaker.Bake(SampleTower.Create(Vector3.zero, 3, 2, 2), Asset);
            yield return new EnterPlayMode();
            var tower = Object.FindAnyObjectByType<BakedBuilding>();
            for (int i = 0; i < 5; i++) yield return null;
            var level = tower.gameObject.scene;
            int scenes = SceneManager.sceneCount;
            var ends = new uint[2];
            for (int run = 0; run < ends.Length; run++)
            {
                var benchmark = Small(tower);
                float until = Time.realtimeSinceStartup + 120f;
                while (benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(benchmark.Results.Count, Is.EqualTo(1), "the benchmark ends");
                ends[run] = benchmark.Results[0].checksum;
                Object.Destroy(benchmark.gameObject);
                yield return UntilOnly(scenes);
                Assert.That(SceneManager.sceneCount, Is.EqualTo(scenes), "its physics went with it");
                Assert.That(RuptureWorld.Physics, Is.EqualTo(Physics.defaultPhysicsScene));
            }
            Debug.Log($"SHAPE two benchmarks in one play: {ends[0]:x8} and {ends[1]:x8}");
            Assert.That(ends[1], Is.EqualTo(ends[0]), "the second does the work of the first");

            var stopped = Small(tower);
            for (int i = 0; i < 200; i++) yield return null;
            Assert.That(stopped.IsRunning);
            stopped.enabled = false;
            yield return UntilOnly(scenes);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(scenes), "stopped half way, its physics goes too");
            Assert.That(tower.gameObject.activeSelf && tower.gameObject.scene == level);
            var field = RubbleField.Instance;
            Assert.That(field && field.gameObject.scene == level, "the rubble field is the level's");

            // One that is still at it when Play stops.
            Small(tower);
            for (int i = 0; i < 200; i++) yield return null;
            yield return new ExitPlayMode();
        }

        /// <summary>Bullet marks are a look: a tower that has them falls as one that has none does, and they leave with it.</summary>
        [UnityTest]
        public IEnumerator MarksOnATowerChangeNothingOfItsFall()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BreakableBuildingBaker.Bake(SampleTower.Create(Vector3.zero, 3, 2, 2), Asset);
            yield return new EnterPlayMode();
            var tower = Object.FindAnyObjectByType<BakedBuilding>();
            var ends = new uint[2];
            for (int run = 0; run < ends.Length; run++)
            {
                int scenes = SceneManager.sceneCount, most = 0;
                var benchmark = Small(tower);
                benchmark.marks = run * 40;
                for (float until = Time.realtimeSinceStartup + 120f; benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until;)
                {
                    most = Mathf.Max(most, RuptureMarks.Count);
                    yield return null;
                }

                Assert.That(benchmark.Results.Count, Is.EqualTo(1), "the benchmark ends");
                ends[run] = benchmark.Results[0].checksum;
                Assert.That(most, run == 0 ? Is.Zero : Is.GreaterThan(20), "marks where they are asked for, on all but the openings");
                Assert.That(benchmark.Report.Contains("40 bullet marks"), Is.EqualTo(run == 1), "the report says so");
                Assert.That(RuptureMarks.Count, Is.Zero, "they left with the tower");
                Object.Destroy(benchmark.gameObject);
                yield return UntilOnly(scenes);
            }

            Assert.That(ends[1], Is.EqualTo(ends[0]), "every piece ends where it did");
            yield return new ExitPlayMode();
        }

        /// <summary>Balls strike the rubble once it lies: the same work each time, and none of them is left behind.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator BallsStrikeTheRubbleOfATower()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var made = SampleTower.Create(Vector3.zero, 3, 2, 2);
            made.GetComponent<BakedBuilding>().rubbleBreaks = true;
            BreakableBuildingBaker.Bake(made, Asset);
            yield return new EnterPlayMode();
            var tower = Object.FindAnyObjectByType<BakedBuilding>();
            var ends = new uint[2];
            for (int run = 0; run < ends.Length; run++)
            {
                int scenes = SceneManager.sceneCount, balls = 0;
                var benchmark = Small(tower);
                benchmark.strikes = 4;
                for (float until = Time.realtimeSinceStartup + 240f; benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until;)
                {
                    balls = Mathf.Max(balls, Object.FindObjectsByType<RuptureProjectile>().Length);
                    yield return null;
                }

                Assert.That(benchmark.Results.Count, Is.EqualTo(1), "the benchmark ends");
                ends[run] = benchmark.Results[0].checksum;
                Assert.That(balls, Is.GreaterThan(1), "the balls came");
                Assert.That(benchmark.Report, Does.Contain("struck by 4 balls"));
                Assert.That(benchmark.Results[0].standingMs, Is.GreaterThan(0f), "and the rubble was measured before them");
                Object.Destroy(benchmark.gameObject);
                yield return UntilOnly(scenes);
                Assert.That(Object.FindObjectsByType<RuptureProjectile>(), Is.Empty, "none is left");
            }

            Assert.That(ends[1], Is.EqualTo(ends[0]), "the same blows end the same");
            yield return new ExitPlayMode();
        }

        // Unity takes a scene away beside the game: a computer that is busy needs more than a few frames for it.
        static IEnumerator UntilOnly(int scenes)
        {
            for (int i = 0; i < 5; i++) yield return null;
            for (float until = Time.realtimeSinceStartup + 10f; SceneManager.sceneCount > scenes && Time.realtimeSinceStartup < until;) yield return null;
        }

        static RuptureBenchmark Small(BakedBuilding tower)
        {
            var benchmark = RuptureBenchmark.Run(tower);
            benchmark.buildingCounts = new[] { 1 };
            benchmark.rubble = new[] { new BenchmarkRubble(1f, 1f) };
            benchmark.seconds = 4f;
            benchmark.standBy = 0;
            benchmark.reportFile = ReportFile;
            return benchmark;
        }
    }
}
