using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>The benchmark measures and reports, and what it found wasteful stays fixed.</summary>
    public class BenchmarkTests
    {
        static string ReportFile => Path.Combine(Application.temporaryCachePath, "rupture-benchmark-test.txt");

        [TearDown]
        public void RemoveReport()
        {
            File.Delete(ReportFile);
            File.Delete(Path.ChangeExtension(ReportFile, ".csv"));
        }

        static BreakableObject Block(Vector3 at, int pieces)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = at;
            cube.transform.localScale = new Vector3(1f, 2f, 1f);
            cube.SetActive(false);
            var b = cube.AddComponent<BreakableObject>();
            b.pieces = pieces; b.holdTogether = false;
            cube.SetActive(true);
            return b;
        }

        static IEnumerator UntilReady(List<BreakableObject> blocks)
        {
            float until = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < until && !blocks.TrueForAll(b => b.IsReady)) yield return null;
            Assert.That(blocks.TrueForAll(b => b.IsReady), "every block is cut and ready within a minute");
        }

        [UnityTest]
        public IEnumerator TheBenchmarkMeasuresEveryNumberAndLeavesTheSceneAsItFoundIt()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            yield return new EnterPlayMode();
            int vSync = QualitySettings.vSyncCount, frameRate = Application.targetFrameRate;
            var camera = Camera.main;
            var holder = new GameObject("Benchmark");
            holder.SetActive(false);
            var benchmark = holder.AddComponent<RuptureBenchmark>();
            benchmark.counts = new[] { 2, 5 };
            benchmark.pieces = 12;
            benchmark.seconds = 0.5f;
            benchmark.reportFile = ReportFile;
            bool finished = false;
            benchmark.Finished += _ => finished = true;
            holder.SetActive(true);
            yield return null;
            Assert.That(benchmark.IsRunning);
            Assert.That(camera.enabled, Is.False, "only the benchmark's own camera draws while it measures");
            float until = Time.realtimeSinceStartup + 120f;
            while (!finished && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(finished, "the benchmark ends");

            Assert.That(benchmark.Results.Count, Is.EqualTo(2));
            Assert.That(benchmark.Results[0].objects, Is.EqualTo(2));
            Assert.That(benchmark.Results[1].objects, Is.EqualTo(5));
            foreach (var r in benchmark.Results)
            {
                Assert.That(r.pieces, Is.GreaterThanOrEqualTo(r.objects * 6), "every object broke into its pieces");
                Assert.That(r.meanMs, Is.GreaterThan(0f));
                Assert.That(r.worstMs, Is.GreaterThanOrEqualTo(r.medianMs));
                Assert.That(r.breakMs, Is.GreaterThan(0f));
                Assert.That(r.Fps, Is.GreaterThan(0f));
            }
            Assert.That(benchmark.Report, Does.Contain("Rupture benchmark").And.Contain("objects"));
            Assert.That(File.Exists(ReportFile), "the report is written");
            Assert.That(File.ReadAllLines(Path.ChangeExtension(ReportFile, ".csv")).Length, Is.EqualTo(3), "a heading and a line for each run");

            Assert.That(benchmark.Comparison, Is.Empty, "there was no earlier run to compare with");

            yield return null;
            Assert.That(benchmark.IsRunning, Is.False);
            Assert.That(Time.captureDeltaTime, Is.EqualTo(0f), "the game's time runs freely again");
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(vSync));
            Assert.That(Application.targetFrameRate, Is.EqualTo(frameRate));
            Assert.That(camera.enabled, "the scene's camera draws again");
            Assert.That(GameObject.Find("Rupture Benchmark Stage"), Is.Null, "the stage is gone");
            Assert.That(RuptureManager.LoosePieces, Is.EqualTo(0), "and so are the pieces");
            yield return new ExitPlayMode();
        }

        static RuptureBenchmark Small()
        {
            var holder = new GameObject("Benchmark");
            holder.SetActive(false);
            var benchmark = holder.AddComponent<RuptureBenchmark>();
            benchmark.counts = new[] { 3, 6 };
            benchmark.pieces = 12;
            benchmark.seconds = 1f;
            benchmark.reportFile = ReportFile;
            holder.SetActive(true);
            return benchmark;
        }

        [UnityTest]
        public IEnumerator TwoRunsDoTheSameWorkAndTheSecondIsComparedWithTheFirst()
        {
            File.Delete(Path.ChangeExtension(ReportFile, ".csv"));
            for (int run = 0; run < 2; run++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                yield return new EnterPlayMode();
                var benchmark = Small();
                float until = Time.realtimeSinceStartup + 120f;
                while (benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(benchmark.Report, Is.Not.Empty, "the run ends");
                Assert.That(benchmark.Results[0].checksum, Is.Not.EqualTo(benchmark.Results[1].checksum), "the checksum tells one run's work from another's");
                if (run == 0) Assert.That(benchmark.Comparison, Is.Empty);
                else
                {
                    // Played afresh, the pieces end where they did the first time: the two runs' times compare.
                    Assert.That(benchmark.Comparison, Does.Contain("Compared with").And.Contain("  yes").And.Not.Contain("  NO"));
                    Assert.That(benchmark.Report, Does.Contain("Result:"));
                }
                yield return new ExitPlayMode();
            }
        }

        [UnityTest]
        public IEnumerator ASecondBenchmarkOfObjectsInOnePlayDoesTheSameWork()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            yield return new EnterPlayMode();
            var ends = new uint[2];
            for (int run = 0; run < ends.Length; run++)
            {
                var benchmark = RuptureBenchmark.Run();
                benchmark.counts = new[] { 6 };
                benchmark.pieces = 12;
                benchmark.seconds = 1f;
                benchmark.reportFile = ReportFile;
                float until = Time.realtimeSinceStartup + 60f;
                while (benchmark.Report.Length == 0 && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(benchmark.Results.Count, Is.EqualTo(1), "the benchmark ends");
                ends[run] = benchmark.Results[0].checksum;
                Object.Destroy(benchmark.gameObject);
                yield return null;
            }
            Debug.Log($"SHAPE two benchmarks of objects in one play: {ends[0]:x8} and {ends[1]:x8}");
            Assert.That(ends[1], Is.EqualTo(ends[0]));
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator APieceCollidesWithItsHullAndAnObjectStandingReadyHoldsLittleMemory()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            yield return null;
#pragma warning disable S1215 // On purpose: the test measures what is still held once the rest is collected.
            long before = System.GC.GetTotalMemory(true);
            var blocks = new List<BreakableObject>();
            for (int i = 0; i < 20; i++) blocks.Add(Block(new Vector3(i * 3f, 1f, 0f), 30));
            yield return UntilReady(blocks);
            yield return null;
            long each = (System.GC.GetTotalMemory(true) - before) / blocks.Count;
#pragma warning restore S1215
            Debug.Log($"benchmark: a block of 30 pieces standing ready holds {each / 1024} KB of script memory");
            // (It held about 600 KB while each piece kept its vertex arrays beside its meshes.)
            Assert.That(each, Is.LessThan(200 * 1024), "a piece's arrays are let go once its meshes are made");

            blocks[0].Break(blocks[0].transform.position, Vector3.right, blocks[0].BreakEnergy);
            Assert.That(blocks[0].Pieces.Count, Is.GreaterThan(15));
            foreach (var piece in blocks[0].Pieces)
            {
                var collider = piece.GetComponent<MeshCollider>();
                Assert.That(collider.convex);
                Assert.That(collider.sharedMesh, Is.Not.Null);
                Assert.That(collider.sharedMesh, Is.Not.EqualTo(piece.GetComponent<MeshFilter>().sharedMesh), "it collides with the hull cooked ahead, not with the mesh it is drawn with");
                Assert.That(collider.bounds.size.magnitude, Is.GreaterThan(0.01f));
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BreakingCostsLittleMoreThanMakingThePieces()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            // Twice: the first round pays for everything the engine and the scripts do once.
            double breaking = 0.0, making = 0.0;
            for (int round = 0; round < 2; round++)
            {
                var blocks = new List<BreakableObject>();
                for (int i = 0; i < 30; i++) blocks.Add(Block(new Vector3(i * 3f, 1f, round * 10f), 30));
                yield return UntilReady(blocks);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                int pieces = 0;
                foreach (var b in blocks) { b.Break(b.transform.position, Vector3.right, b.BreakEnergy); pieces += b.Pieces.Count; }
                breaking = clock.Elapsed.TotalMilliseconds;

                // The least a piece can cost: an object with a mesh, a renderer, a cooked convex collider and a body.
                var meshes = new List<(Mesh drawn, Mesh hull)>();
                foreach (var b in blocks)
                    foreach (var piece in b.Pieces) meshes.Add((piece.GetComponent<MeshFilter>().sharedMesh, piece.GetComponent<MeshCollider>().sharedMesh));
                clock.Restart();
                foreach (var (drawn, hull) in meshes)
                {
                    var go = new GameObject("Plain piece");
                    go.transform.position = new Vector3(0f, 50f + round, 0f);
                    var collider = go.AddComponent<MeshCollider>();
                    collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning |
                                              MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
                    collider.convex = true;
                    collider.sharedMesh = hull;
                    go.AddComponent<MeshFilter>().sharedMesh = drawn;
                    go.AddComponent<MeshRenderer>();
                    go.AddComponent<Rigidbody>().isKinematic = true;
                }
                making = clock.Elapsed.TotalMilliseconds;
                Assert.That(pieces, Is.EqualTo(meshes.Count));
                yield return null;
            }
            Debug.Log($"benchmark: breaking 30 blocks took {breaking:F1} ms, making as many plain pieces {making:F1} ms");
            // (It was about four times, while each piece's collider was cooked twice from the mesh it is drawn with.)
            Assert.That(breaking, Is.LessThan(making * 2.5 + 2.0), "a break does little more than make its pieces");
            yield return new ExitPlayMode();
        }
    }
}
