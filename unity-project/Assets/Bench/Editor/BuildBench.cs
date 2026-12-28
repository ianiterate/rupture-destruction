using System;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Makes the program that tools/bench.sh runs: the benchmark in an empty scene, a release build. What it makes in the project it takes away again.</summary>
static class BuildBench
{
    const string Folder = "Assets/BenchMade";

    static void Mac()
    {
        string[] given = Environment.GetCommandLineArgs();
        bool made = false;
        try { made = Make(given[Array.IndexOf(given, "-to") + 1]); }
        finally
        {
            GraphicsSettings.defaultRenderPipeline = null;
            AssetDatabase.DeleteAsset(Folder);
        }

        EditorApplication.Exit(made ? 0 : 1);
    }

    static bool Make(string to)
    {
        AssetDatabase.DeleteAsset(Folder);
        AssetDatabase.CreateFolder("Assets", "BenchMade");
        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(renderer, Folder + "/Renderer.asset");
        var pipeline = UniversalRenderPipelineAsset.Create(renderer);
        AssetDatabase.CreateAsset(pipeline, Folder + "/Pipeline.asset");
        GraphicsSettings.defaultRenderPipeline = pipeline;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var tower = SampleTower.Create(Vector3.zero);
        BreakableBuildingBaker.Bake(tower, Folder + "/Tower.asset");
        // (Kept as a prefab: in the scene it would stand beside what is measured.)
        var kept = PrefabUtility.SaveAsPrefabAsset(tower.gameObject, Folder + "/Tower.prefab");
        UnityEngine.Object.DestroyImmediate(tower.gameObject);
        new GameObject("Benchmark").AddComponent<BenchPlayer>().Building = kept.GetComponent<BakedBuilding>();
        string path = Folder + "/Bench.unity";
        EditorSceneManager.SaveScene(scene, path);

        PlayerSettings.enableFrameTimingStats = true;   // (the graphics card's time)
        PlayerSettings.runInBackground = true;
        var report = BuildPipeline.BuildPlayer(new[] { path }, to, BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log($"Benchmark: build {report.summary.result}, {report.summary.totalSize / 1e6:0} MB, {report.summary.totalErrors} errors");
        return report.summary.result == BuildResult.Succeeded;
    }
}
