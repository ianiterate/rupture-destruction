using System.Collections.Generic;
using System.IO;
using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // The asset a bake is saved to, and what is kept inside it.
    public static partial class StructureBaker
    {
        // The bake itself, without a word about what floats. (A cancelled or failed one leaves the asset already there as it was.)
        internal static BakedStructure MakeAsset(IList<BakeElement> elements, IList<BakeJoint> joints, string assetPath, BakeOptions options)
        {
            var draft = new Draft(elements);
            BakedStructure baked;
            try { baked = Make(draft, joints, options ?? new BakeOptions()); }
            catch
            {
                foreach (var mesh in draft.meshes) if (mesh) Object.DestroyImmediate(mesh);
                throw;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                ForgetSurfaces();
                draft.decorations.Forget();
            }
            baked = PutAt(baked, assetPath);
            foreach (var mesh in draft.meshes) AssetDatabase.AddObjectToAsset(mesh, baked);
            LetThemInstance(baked);
            KeepPhysical(baked);
            KeepWholes(baked);
            EditorUtility.SetDirty(baked);
            AssetDatabase.SaveAssetIfDirty(baked);
            return baked;
        }

        // Baked again over an asset already there, it stays the same asset: what refers to it still does.
        static BakedStructure PutAt(BakedStructure baked, string assetPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            baked.name = Path.GetFileNameWithoutExtension(assetPath);   // an asset is named after its file
            var existing = AssetDatabase.LoadAssetAtPath<BakedStructure>(assetPath);
            if (!existing) { AssetDatabase.CreateAsset(baked, assetPath); return baked; }
            // A mesh the pieces still show (kept here by an earlier bake) stays.
            var shown = new HashSet<Object>();
            foreach (var shape in baked.shapes) if (shape.whole) shown.Add(shape.whole);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPath)) if (o && o != existing && !shown.Contains(o)) Object.DestroyImmediate(o, true);
            EditorUtility.CopySerialized(baked, existing);
            Object.DestroyImmediate(baked);
            return existing;
        }

        // Loose pieces and debris are drawn instanced: the materials must say so, or a built player leaves
        // those shader variants out and draws nothing.
        static void LetThemInstance(BakedStructure baked)
        {
            for (int i = 0; i < baked.materials.Length; i++)
            {
                var m = baked.materials[i];
                if (!m || m.enableInstancing) continue;
                if (Editable(m)) { m.enableInstancing = true; EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); continue; }
                // A material that cannot be changed (one of a package's own, such as the default material new
                // cubes get) or that is no asset at all: an instanced copy is kept inside the baked asset.
                var copy = new Material(m) { name = m.name, enableInstancing = true };
                AssetDatabase.AddObjectToAsset(copy, baked);
                baked.materials[i] = copy;
            }
        }

        // Whether a material is an asset this project may change: not one inside a read-only package.
        static bool Editable(Material m)
        {
            string path = AssetDatabase.GetAssetPath(m);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase)) return false;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
            return package == null || package.source == UnityEditor.PackageManager.PackageSource.Embedded || package.source == UnityEditor.PackageManager.PackageSource.Local;
        }

        // A physical material that is not an asset of its own (made in code) is kept inside the baked asset.
        static void KeepPhysical(BakedStructure baked)
        {
            for (int i = 0; i < baked.physical.Length; i++)
                if (baked.physical[i] && !AssetDatabase.Contains(baked.physical[i])) baked.physical[i] = CopyIn(baked.physical[i], baked);
        }

        // So is a mesh that an element was given and that is not an asset (made or scaled in code).
        // A copy: the mesh itself stays with the scene object that shows it, whatever happens to this asset.
        static void KeepWholes(BakedStructure baked)
        {
            var copies = new Dictionary<Mesh, Mesh>();
            foreach (var shape in baked.shapes)
            {
                if (!shape.whole || AssetDatabase.Contains(shape.whole)) continue;
                if (!copies.TryGetValue(shape.whole, out var copy)) copies[shape.whole] = copy = CopyIn(shape.whole, baked);
                shape.whole = copy;
            }
        }

        static T CopyIn<T>(T original, BakedStructure baked)
            where T : Object
        {
            var copy = Object.Instantiate(original);
            copy.name = original.name;
            copy.hideFlags = HideFlags.None;
            AssetDatabase.AddObjectToAsset(copy, baked);
            return copy;
        }
    }
}
