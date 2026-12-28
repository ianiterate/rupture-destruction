using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Where the Editor saves what it makes of an object in a scene.</summary>
    static class AssetPlace
    {
        /// <summary>A path that is still free, beside the object's scene or prefab and named after both.</summary>
        /// <param name="go">The object.</param>
        /// <param name="ending">What the name ends with, such as "Baked".</param>
        /// <returns>The path of an asset file, in a folder that is there.</returns>
        internal static string Beside(GameObject go, string ending)
        {
            string folder = "Assets/Rupture";
            var stage = PrefabStageUtility.GetPrefabStage(go);
            string owner = stage != null ? stage.assetPath : go.scene.path;
            if (!string.IsNullOrEmpty(owner)) folder = FolderOf(owner);
            string stem = string.IsNullOrEmpty(owner) ? go.name : $"{Path.GetFileNameWithoutExtension(owner)}_{go.name}";
            foreach (char c in Path.GetInvalidFileNameChars()) stem = stem.Replace(c, '_');
            // A new, unsaved scene has no folder: the asset goes in Assets/Rupture, made if need be.
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(FolderOf(folder), Path.GetFileName(folder));
            return AssetDatabase.GenerateUniqueAssetPath($"{folder}/{stem}_{ending}.asset");
        }

        static string FolderOf(string path) => Path.GetDirectoryName(path).Replace('\\', '/');
    }
}
