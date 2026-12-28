using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// Keeps the bakes small. Parts of a building that are the same solid share one of a few meshes, so that each is cut a few ways and not a
    /// hundred; and what is stored is compressed.
    /// </summary>
    static class Alike
    {
        const int Ways = 3;     // so that no two neighbours break the same

        /// <summary>Has the parts of a building share their meshes.</summary>
        /// <param name="building">It, before it is baked.</param>
        internal static void Share(GameObject building)
        {
            var known = new Dictionary<string, List<Mesh>>();
            var met = new Dictionary<string, int>();
            foreach (var part in building.GetComponentsInChildren<MeshFilter>())
            {
                string key = KeyOf(part);
                if (!known.TryGetValue(key, out var ways)) known[key] = ways = new List<Mesh>();
                met[key] = met.TryGetValue(key, out int before) ? before + 1 : 0;
                if (ways.Count < Ways) ways.Add(part.sharedMesh);
                else part.sharedMesh = ways[met[key] % Ways];
            }
        }

        // (Where the rows of bricks lie matters too: they run on from one part to the next.)
        static string KeyOf(MeshFilter part)
        {
            var mesh = part.sharedMesh;
            var look = part.GetComponent<MeshRenderer>().sharedMaterial;
            Vector3Int size = Vector3Int.RoundToInt(mesh.bounds.size * 1000f), middle = Vector3Int.RoundToInt(mesh.bounds.center * 1000f);
            return $"{look.name}/{mesh.vertexCount}/{size}/{middle}/{(look.name == "Brick" ? mesh.uv[0].ToString("F3") : "")}";
        }

        /// <summary>Stores the meshes of a bake in less room. Their corners stay within a tenth of a millimetre of where they were.</summary>
        /// <param name="path">The bake.</param>
        internal static void Compress(string path)
        {
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
            {
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);
                EditorUtility.SetDirty(mesh);
            }
        }
    }
}
