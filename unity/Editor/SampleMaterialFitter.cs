using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Makes Rupture's imported samples draw under the render pipeline the project uses. A sample ships its
    /// materials three times, in folders named URP, BuiltIn and HDRP beside the ones its scenes use; fitting
    /// copies the set for the pipeline in use over those, so the scenes need no change. It runs by itself when
    /// a sample is imported, and from Window > Rupture > Fit Sample Materials To Render Pipeline after a change of pipeline.
    /// </summary>
    public static class SampleMaterialFitter
    {
        /// <summary>Where the Package Manager puts Rupture's samples.</summary>
        public const string SamplesFolder = "Assets/Samples/Rupture";

        /// <summary>The folder, beside a sample's materials, that holds the set for the pipeline in use; empty for a pipeline Rupture has no set for.</summary>
        public static string SetFolder => RupturePipeline.Current switch
        {
            RenderPipelineKind.BuiltIn => "BuiltIn",
            RenderPipelineKind.Universal => "URP",
            RenderPipelineKind.HighDefinition => "HDRP",
            _ => string.Empty,
        };

        /// <summary>Fits every sample material under a folder to the pipeline in use.</summary>
        /// <param name="root">The folder to look in; Rupture's imported samples by default.</param>
        /// <returns>How many materials were changed.</returns>
        public static int Fit(string root = SamplesFolder)
        {
            string set = SetFolder;
            if (set.Length == 0 || !AssetDatabase.IsValidFolder(root)) return 0;
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string folder = Path.GetDirectoryName(path).Replace('\\', '/');
                if (Path.GetFileName(folder) != set) continue;
                string target = $"{Path.GetDirectoryName(folder).Replace('\\', '/')}/{Path.GetFileName(path)}";
                var from = AssetDatabase.LoadAssetAtPath<Material>(path);
                var to = AssetDatabase.LoadAssetAtPath<Material>(target);
                if (!from || !to || to.shader == from.shader) continue;
                EditorUtility.CopySerialized(from, to);
                EditorUtility.SetDirty(to);
                AssetDatabase.SaveAssetIfDirty(to);
                changed++;
            }
            return changed;
        }

        static string Said(int changed)
        {
            if (!AssetDatabase.IsValidFolder(SamplesFolder)) return "No Rupture sample is imported (Package Manager > Rupture > Samples).";
            if (SetFolder.Length == 0) return "Rupture has no sample materials for this render pipeline: give the samples' materials a shader of your pipeline.";
            if (changed > 0) return $"{changed} sample materials now use the {RupturePipeline.Current} pipeline's shaders.";
            return "The sample materials already fit this render pipeline.";
        }

        [MenuItem("Window/Rupture/Fit Sample Materials To Render Pipeline")]
        static void Menu()
        {
            int changed = Fit();
            EditorUtility.DisplayDialog("Rupture", Said(changed), "OK");
        }
    }
}
