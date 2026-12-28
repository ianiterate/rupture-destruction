using Rupture.Baked;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Window > Rupture > Benchmark: measures what breaking costs on this machine (see <see cref="RuptureBenchmark"/>).</summary>
    public static class RuptureBenchmarkMenu
    {
        /// <summary>
        /// Run the benchmark. In Play mode it starts in the scene that is playing; otherwise it opens a new, empty
        /// scene (after offering to save the open one), puts a benchmark in it and presses Play.
        /// </summary>
        [MenuItem("Window/Rupture/Benchmark")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { RuptureBenchmark.Run(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Rupture Benchmark").AddComponent<RuptureBenchmark>();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Measure whole collapses: bakes a Sample Tower in a new, empty scene (its baked asset is kept as
        /// Assets/Rupture/Benchmark Tower_Baked.asset), and brings copies of it down once for each chunk size and
        /// amount in <see cref="RuptureBenchmark.rubble"/>.
        /// </summary>
        [MenuItem("Window/Rupture/Benchmark Buildings")]
        public static void RunBuildings()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Rupture: stop Play mode first. In a scene that is playing, call RuptureBenchmark.Run(building)."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tower = SampleTower.Create(Vector3.zero);
            BreakableBuildingBaker.Bake(tower, TowerAsset);
            var benchmark = new GameObject("Rupture Benchmark").AddComponent<RuptureBenchmark>();
            benchmark.building = tower.GetComponent<BakedBuilding>();
            benchmark.seconds = 8f;
            EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Measure one baked building as a plan has it: opens a new, empty scene (after offering to save the open one), brings
        /// so many of it down at once with the others standing beside them, and shows the report.
        /// </summary>
        /// <param name="baked">The baked building.</param>
        /// <param name="falling">How many come down at once.</param>
        /// <param name="standBy">How many more stand beside them.</param>
        public static void RunBuilding(BakedStructure baked, int falling = 1, int standBy = 0)
        {
            if (!baked || EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var building = new GameObject(baked.name).AddComponent<BakedBuilding>();
            building.structure = baked;
            var benchmark = new GameObject("Rupture Benchmark").AddComponent<RuptureBenchmark>();
            benchmark.building = building;
            benchmark.buildingCounts = new[] { Mathf.Max(1, falling) };
            benchmark.standBy = Mathf.Max(0, standBy);
            benchmark.rubble = new[] { new BenchmarkRubble(1f, 1f) };
            benchmark.seconds = 8f;
            EditorApplication.EnterPlaymode();
        }

        const string TowerAsset = "Assets/Rupture/Benchmark Tower_Baked.asset";
    }
}
