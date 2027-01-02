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

    static void Mac() => Build(BuildTarget.StandaloneOSX);

    static void Web() => Build(BuildTarget.WebGL);

    // (There the browser has compute shaders, so loose pieces are drawn together.)
    static void WebGpu()
    {
        page = GraphicsDeviceType.WebGPU;
        Build(BuildTarget.WebGL);
    }

    static GraphicsDeviceType page = GraphicsDeviceType.OpenGLES3;

    static void Build(BuildTarget target)
    {
        string[] given = Environment.GetCommandLineArgs();
        bool made = false;
        try { made = Make(given[Array.IndexOf(given, "-to") + 1], target); }
        finally
        {
            GraphicsSettings.defaultRenderPipeline = null;
            AssetDatabase.DeleteAsset(Folder);
        }

        EditorApplication.Exit(made ? 0 : 1);
    }

    // (Kept as a prefab: in the scene it would stand beside what is measured.)
    static BakedBuilding Tower(string name, bool rubbleBreaks)
    {
        var tower = SampleTower.Create(Vector3.zero);
        tower.GetComponent<BakedBuilding>().rubbleBreaks = rubbleBreaks;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        BreakableBuildingBaker.Bake(tower, $"{Folder}/{name}.asset");
        Debug.Log($"Benchmark: build of {name}, baked in {clock.Elapsed.TotalSeconds:0.0} s, {new System.IO.FileInfo($"{Folder}/{name}.asset").Length / 1e6:0.0} MB");
        var kept = PrefabUtility.SaveAsPrefabAsset(tower.gameObject, $"{Folder}/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(tower.gameObject);
        return kept.GetComponent<BakedBuilding>();
    }

    static bool Make(string to, BuildTarget target)
    {
        AssetDatabase.DeleteAsset(Folder);
        AssetDatabase.CreateFolder("Assets", "BenchMade");
        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(renderer, Folder + "/Renderer.asset");
        var pipeline = UniversalRenderPipelineAsset.Create(renderer);
        AssetDatabase.CreateAsset(pipeline, Folder + "/Pipeline.asset");
        GraphicsSettings.defaultRenderPipeline = pipeline;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var player = new GameObject("Benchmark").AddComponent<BenchPlayer>();
        // (The towers are large for a page, which measures the walls.)
        bool web = target == BuildTarget.WebGL;
        if (!web) (player.Building, player.BreaksAgain) = (Tower("Tower", false), Tower("Tower that breaks again", true));
        player.gameObject.AddComponent<BenchScenes>().All = BenchTemplates.Make(Folder, web);
        string path = Folder + "/Bench.unity";
        EditorSceneManager.SaveScene(scene, path);

        PlayerSettings.enableFrameTimingStats = true;   // (the graphics card's time)
        PlayerSettings.runInBackground = true;
        if (web)
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, new[] { page });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        }

        var report = BuildPipeline.BuildPlayer(new[] { path }, to, target, BuildOptions.None);
        Debug.Log($"Benchmark: build {report.summary.result}, {report.summary.totalSize / 1e6:0} MB, {report.summary.totalErrors} errors");
        return report.summary.result == BuildResult.Succeeded;
    }
}
