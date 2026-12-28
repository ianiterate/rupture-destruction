// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Puts the pieces an object was cut into together as one that can be saved.</summary>
    static class PiecesPacker
    {
        /// <summary>The cut as an asset that is not saved yet.</summary>
        /// <param name="target">What was cut.</param>
        /// <param name="cut">Its pieces.</param>
        /// <param name="fingerprint">What they were cut from (see <see cref="CutFingerprint"/>).</param>
        internal static BakedPieces Pack(BreakableObject target, CutPieces cut, string fingerprint)
        {
            int n = cut.arrays.Count;
            var baked = ScriptableObject.CreateInstance<BakedPieces>();
            target.Solid.CutSource(out var source, out var scale);
            baked.source = source;
            baked.scale = scale;
            baked.sourceVertices = source ? source.vertexCount : 0;
            baked.sourceBounds = source ? source.bounds : default;
            baked.fingerprint = fingerprint;
            baked.meshes = new Mesh[n]; baked.hulls = new Mesh[n]; baked.slots = new int[n]; baked.volumes = new float[n];
            for (int i = 0; i < n; i++)
            {
                var a = cut.arrays[i];
                baked.meshes[i] = a.ToMesh($"{target.name} piece {i}");
                baked.hulls[i] = a.hull.Length >= 4 ? a.HullMesh($"{target.name} piece {i}") : null;
                baked.slots[i] = a.slots;
                baked.volumes[i] = a.volume;
            }

            PackNeighbours(baked, cut);
            if (cut.arrays.Exists(a => a.layers != null)) PackLayers(baked, cut);
            return baked;
        }

        // Which pieces touch: one list for all of them, and where each piece's own begins.
        static void PackNeighbours(BakedPieces baked, CutPieces cut)
        {
            int n = cut.arrays.Count;
            var touching = new List<int>();
            baked.neighbourStart = new int[n + 1];
            for (int i = 0; i < n; i++)
            {
                baked.neighbourStart[i] = touching.Count;
                if (cut.neighbours != null && i < cut.neighbours.Length && cut.neighbours[i] != null) touching.AddRange(cut.neighbours[i]);
            }

            baked.neighbourStart[n] = touching.Count;
            baked.neighbours = touching.ToArray();
        }

        // The materials that lie over each piece's own, in the same way.
        static void PackLayers(BakedPieces baked, CutPieces cut)
        {
            int n = cut.arrays.Count;
            var layers = new List<int>();
            baked.layerStart = new int[n + 1]; baked.ownVertices = new int[n];
            for (int i = 0; i < n; i++)
            {
                baked.layerStart[i] = layers.Count;
                baked.ownVertices[i] = cut.arrays[i].bare;
                foreach (var layer in cut.arrays[i].layers) layers.Add(layer.material * 2 + (layer.inside ? 1 : 0));
            }

            baked.layerStart[n] = layers.Count;
            baked.layers = layers.ToArray();
        }
    }
}
