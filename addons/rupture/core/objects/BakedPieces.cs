// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A <see cref="BreakableObject"/>'s pieces, cut in the Editor and saved: their meshes, their colliders' hulls
    /// and which piece touches which. An object that has one cuts nothing when the scene starts. Made with the
    /// Save Cut button on a Breakable Object (or <c>BreakableObjectBaker.Bake</c> from an editor script); objects
    /// with the same mesh, scale and settings can share one.
    /// </summary>
    public sealed class BakedPieces : ScriptableObject
    {
        /// <summary>The mesh the pieces were cut from.</summary>
        [Tooltip("The mesh the pieces were cut from.")]
        public Mesh source;
        /// <summary>The scale the object had when it was cut: pieces are cut at real size, so they fit only an object of this scale.</summary>
        [Tooltip("The scale the object had when it was cut: pieces are cut at real size, so they fit only an object of this scale.")]
        public Vector3 scale = Vector3.one;
        /// <summary>How many vertices that mesh had. With <see cref="sourceBounds"/> it recognises a mesh that is not an asset (one made by a script and kept in the scene), which <see cref="source"/> cannot point at once the scene is opened again.</summary>
        [Tooltip("How many vertices that mesh had: with Source Bounds it recognises a mesh that lives in the scene, not in an asset.")]
        public int sourceVertices;
        /// <summary>That mesh's bounds, in its own space.</summary>
        [Tooltip("That mesh's bounds, in its own space.")]
        public Bounds sourceBounds;
        /// <summary>The pieces' meshes, in the object's own space at real size.</summary>
        [Tooltip("The pieces' meshes, in the object's own space at real size.")]
        public Mesh[] meshes = System.Array.Empty<Mesh>();
        /// <summary>Each piece's convex hull for its collider (none: the piece's own mesh is used).</summary>
        [Tooltip("Each piece's convex hull for its collider (none: the piece's own mesh is used).")]
        public Mesh[] hulls = System.Array.Empty<Mesh>();
        /// <summary>For each piece, bit 0: it has outer surface; bit 1: it has broken faces.</summary>
        [Tooltip("For each piece, bit 0: it has outer surface; bit 1: it has broken faces.")]
        public int[] slots = System.Array.Empty<int>();
        /// <summary>Each piece's volume, m3.</summary>
        [Tooltip("Each piece's volume, m3.")]
        public float[] volumes = System.Array.Empty<float>();
        /// <summary>Where each piece's neighbours start in <see cref="neighbours"/> (one more entry than there are pieces).</summary>
        [Tooltip("Where each piece's neighbours start in Neighbours (one more entry than there are pieces).")]
        public int[] neighbourStart = System.Array.Empty<int>();
        /// <summary>The pieces each piece shares a face with, piece after piece.</summary>
        [Tooltip("The pieces each piece shares a face with, piece after piece.")]
        public int[] neighbours = System.Array.Empty<int>();
        /// <summary>Where each piece's sub-meshes start in <see cref="layers"/> (one more entry than there are pieces). Empty: every piece is one surface and one inside.</summary>
        [Tooltip("Where each piece's sub-meshes start in Layers (one more entry than there are pieces). Empty: every piece is one surface and one inside.")]
        public int[] layerStart = System.Array.Empty<int>();
        /// <summary>For each sub-mesh of each piece the number of its material, doubled, and one more for broken faces.</summary>
        [Tooltip("For each sub-mesh of each piece the number of its material, doubled, and one more for broken faces.")]
        public int[] layers = System.Array.Empty<int>();
        /// <summary>How many of each piece's vertices are its own, before those of the decoration on it. 0: all.</summary>
        [Tooltip("How many of each piece's vertices are its own, before those of the decoration on it. 0: all.")]
        public int[] ownVertices = System.Array.Empty<int>();
        /// <summary>What the pieces were cut from (mesh, scale and cut settings), as a fingerprint: the Inspector tells by it when the saved cut is out of date.</summary>
        [Tooltip("What the pieces were cut from (mesh, scale and cut settings), as a fingerprint: the Inspector tells by it when the saved cut is out of date.")]
        public string fingerprint = "";

        /// <summary>How many pieces.</summary>
        public int Count => meshes != null ? meshes.Length : 0;

        /// <summary>Whether these pieces fit an object with this mesh at this scale (its lossy scale).</summary>
        /// <param name="mesh">The object's mesh.</param>
        /// <param name="lossyScale">The object's scale in the world.</param>
        public bool Fits(Mesh mesh, Vector3 lossyScale)
        {
            if (Count == 0 || !mesh) return false;
            // (A mesh kept in the scene cannot be pointed at from an asset: it is known by its size instead.)
            if (mesh != source && (source || !SameShape(mesh))) return false;
            if (hulls.Length != Count || slots.Length != Count || volumes.Length != Count || neighbourStart.Length != Count + 1) return false;
            foreach (var m in meshes) if (!m) return false;
            Vector3 d = lossyScale - scale;
            return d.sqrMagnitude <= 1e-6f * Mathf.Max(1f, scale.sqrMagnitude);
        }

        // The sub-meshes of a piece. False: it has only a surface and an inside.
        internal bool LayersOf(int piece, out System.Collections.Generic.List<MeshSlicer.Part.Arrays.Layer> list)
        {
            list = null;
            if (layerStart.Length != Count + 1) return false;
            list = new System.Collections.Generic.List<MeshSlicer.Part.Arrays.Layer>();
            for (int i = layerStart[piece]; i < layerStart[piece + 1]; i++)
                list.Add(new MeshSlicer.Part.Arrays.Layer { material = layers[i] >> 1, inside = (layers[i] & 1) != 0 });
            return true;
        }

        bool SameShape(Mesh mesh)
        {
            if (sourceVertices <= 0 || mesh.vertexCount != sourceVertices) return false;
            Bounds b = mesh.bounds;
            float slack = 1e-4f * Mathf.Max(1f, sourceBounds.size.magnitude);
            return (b.center - sourceBounds.center).magnitude <= slack && (b.size - sourceBounds.size).magnitude <= slack;
        }
    }
}
