using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    // Saves the pieces as they are cut now as a prefab: one child for each piece, its meshes kept in one asset beside it.
    public partial class BreakableObjectEditor
    {
        static void SavePrefab(BreakableObject b)
        {
            string path = EditorUtility.SaveFilePanelInProject("Save pieces as prefab", b.name + " pieces", "prefab", "Where to save the pieces.");
            if (!string.IsNullOrEmpty(path)) SavePrefab(b, path);
        }

        internal static GameObject SavePrefab(BreakableObject b, string path)
        {
            var pieces = b.Cutting.PreviewCut();
            if (pieces.Count == 0) { Debug.LogWarning($"{b.name}: nothing to save; is its mesh readable?", b); return null; }
            b.Looks.Materials(out var faces, out var broken);

            string meshPath = System.IO.Path.ChangeExtension(path, null) + " meshes.asset";
            Mesh meshes = null;
            void Keep(Mesh m)
            {
                if (!meshes) { meshes = m; AssetDatabase.CreateAsset(m, meshPath); }
                else AssetDatabase.AddObjectToAsset(m, meshes);
            }
            var root = new GameObject(b.name + " pieces");
            try
            {
                for (int i = 0; i < pieces.Count; i++)
                {
                    var a = pieces[i];
                    var mesh = a.ToMesh($"{b.name} piece {i}");
                    Keep(mesh);
                    var piece = new GameObject(mesh.name);
                    piece.transform.SetParent(root.transform, false);
                    piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                    piece.AddComponent<MeshRenderer>().sharedMaterials = PieceLooks.Wear(a, faces, broken);
                    if (a.hull.Length >= 4)
                    {
                        var hull = a.HullMesh(mesh.name);
                        Keep(hull);
                        var collider = piece.AddComponent<MeshCollider>();
                        collider.convex = true;
                        collider.sharedMesh = hull;
                    }
                }
                if (meshes) AssetDatabase.SaveAssetIfDirty(meshes);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                EditorGUIUtility.PingObject(prefab);
                Debug.Log($"Saved {pieces.Count} pieces of {b.name} to {path}. Place it where {b.name} stands: its pieces are at real size, so leave its scale at 1.", prefab);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
