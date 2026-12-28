using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Cuts a <see cref="BreakableObject"/> in the Editor and saves its pieces as a <see cref="BakedPieces"/>
    /// asset, so nothing is cut when the scene starts. The Save Cut button on the component does this; call it
    /// from a build script to cut every object ahead.
    /// </summary>
    public static class BreakableObjectBaker
    {
        /// <summary>
        /// Cut the object as its settings say now and save the pieces. The asset goes beside the object's scene
        /// or prefab (or to <paramref name="assetPath"/>), replacing the one it had, and the object is set to use it.
        /// </summary>
        /// <param name="target">The object to cut. It needs a readable mesh, on a Mesh Filter or a Skinned Mesh Renderer (cut in its rest pose).</param>
        /// <param name="assetPath">Where to save, such as "Assets/Cuts/Vase.asset". Null: beside its scene or prefab.</param>
        /// <returns>The saved pieces, or null when the object cannot be cut (said in the Console).</returns>
        public static BakedPieces Bake(BreakableObject target, string assetPath = null)
        {
            if (!target) return null;
            var cut = target.Cutting.CutToSave();
            if (cut == null || cut.arrays.Count == 0)
            {
                Debug.LogWarning($"{target.name}: nothing to save. It needs a readable, closed mesh, on a Mesh Filter or on a Skinned Mesh Renderer with Skinned Cut set to Ahead.", target);
                return null;
            }
            var baked = Save(PiecesPacker.Pack(target, cut, Fingerprint(target)), assetPath ?? AssetPathFor(target));
            Undo.RecordObject(target, "Save cut");
            target.baked = baked;
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            return baked;
        }

        // Saves it over the asset that is there, so whatever else refers to that still does. Returns the asset.
        static BakedPieces Save(BakedPieces baked, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<BakedPieces>(assetPath);
            if (existing)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPath)) if (o && o != existing) Object.DestroyImmediate(o, true);
                baked.name = existing.name;   // copied with the rest: the asset keeps its name
                EditorUtility.CopySerialized(baked, existing);
                Object.DestroyImmediate(baked);
                baked = existing;
            }
            else
            {
                baked.name = Path.GetFileNameWithoutExtension(assetPath);
                AssetDatabase.CreateAsset(baked, assetPath);
            }

            foreach (var mesh in baked.meshes) AssetDatabase.AddObjectToAsset(mesh, baked);
            foreach (var hull in baked.hulls) if (hull) AssetDatabase.AddObjectToAsset(hull, baked);
            EditorUtility.SetDirty(baked);
            AssetDatabase.SaveAssetIfDirty(baked);
            return baked;
        }

        /// <summary>Whether the object's saved cut still matches its mesh, scale and cut settings. False when it has none.</summary>
        /// <param name="target">The object to check.</param>
        public static bool UpToDate(BreakableObject target) =>
            target && target.baked && target.baked.fingerprint == Fingerprint(target);

        /// <summary>
        /// What an object's pieces are cut from, as a short text: its mesh, scale and every setting that shapes
        /// the cut. Steady while none of them changes.
        /// </summary>
        /// <param name="target">The object.</param>
        public static string Fingerprint(BreakableObject target)
            => CutFingerprint.Of(target, mesh => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id) ? $"{guid}:{id}" : mesh.name);

        /// <summary>The asset an object's cut is saved to when no path is given: the one it has, or a new one beside its scene or prefab, named after it.</summary>
        /// <param name="target">The object.</param>
        public static string AssetPathFor(BreakableObject target)
        {
            if (target.baked && !Shared(target) && AssetDatabase.GetAssetPath(target.baked) is { Length: > 0 } existing) return existing;
            return AssetPlace.Beside(target.gameObject, "Pieces");
        }

        // Another loaded object uses the same saved cut: saving over it would change that one too.
        static bool Shared(BreakableObject target)
        {
            foreach (var other in Object.FindObjectsByType<BreakableObject>(FindObjectsInactive.Include))
                if (other != target && other.baked == target.baked) return true;
            return false;
        }
    }
}
