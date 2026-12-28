using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rupture.EditorTools
{
    /// <summary>Make a <see cref="BrickLayout"/> from a masonry surface's height map.</summary>
    public static class BrickLayoutTools
    {
        [MenuItem("Assets/Rupture/Brick Layout From Height Map")]
        static void FromSelection()
        {
            foreach (var o in Selection.objects)
                if (o is Texture2D) Debug.Log(Create(AssetDatabase.GetAssetPath(o), 1f));
        }

        [MenuItem("Assets/Rupture/Brick Layout From Height Map", true)]
        static bool CanFromSelection() => Selection.activeObject is Texture2D;

        /// <summary>
        /// Read the height map at <paramref name="texturePath"/> (the file itself, so it need not be
        /// readable), measure its joints, and save the layout beside it. Returns a summary.
        /// </summary>
        public static string Create(string texturePath, float tileSize)
        {
            if (!TryRead(texturePath, out var height)) return $"Could not read {texturePath}";
            var layout = BrickLayout.FromHeight(height, tileSize);
            string path = Path.Combine(Path.GetDirectoryName(texturePath) ?? "Assets",
                Path.GetFileNameWithoutExtension(texturePath).Replace("_Height", "") + "_BrickLayout.asset").Replace('\\', '/');
            var old = AssetDatabase.LoadAssetAtPath<BrickLayout>(path);
            if (old)
            {
                layout.name = old.name;
                EditorUtility.CopySerialized(layout, old);
                Object.DestroyImmediate(layout);
                EditorUtility.SetDirty(old);
                layout = old;
            }
            else AssetDatabase.CreateAsset(layout, path);
            AssetDatabase.SaveAssetIfDirty(layout);
            int bricks = 0;
            foreach (var c in layout.courses) bricks += c.joints.Count;
            return $"{path}: {layout.courses.Count} courses, {bricks} bricks per tile";
        }

        // The red of every pixel of a picture's file. (Its rows run bottom-up, as layout heights do.) False: it is no picture.
        static bool TryRead(string texturePath, out float[,] height)
        {
            height = null;
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!picture.LoadImage(File.ReadAllBytes(texturePath))) return false;
                var pixels = picture.GetPixels();
                height = new float[picture.width, picture.height];
                for (int i = 0; i < pixels.Length; i++) height[i % picture.width, i / picture.width] = pixels[i].r;
                return true;
            }
            finally { Object.DestroyImmediate(picture); }
        }
    }
}
