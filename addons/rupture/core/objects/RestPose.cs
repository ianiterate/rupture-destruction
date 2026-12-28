// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A skinned (animated) mesh in its rest pose: whether it can be cut in it, the size its bones draw it at, and the bone
    /// that carries each piece.
    /// </summary>
    static class RestPose
    {
        /// <summary>Whether a skinned mesh can be cut in its rest pose: it has bones, and a bind pose for each.</summary>
        internal static bool Has(SkinnedMeshRenderer skin) =>
            skin && skin.sharedMesh && skin.bones.Length > 0 && skin.bones[0] && skin.sharedMesh.bindposes.Length == skin.bones.Length;

        /// <summary>The size the bones draw the mesh at, which need not be the object's own scale.</summary>
        internal static Vector3 Scale(SkinnedMeshRenderer skin) => (skin.bones[0].localToWorldMatrix * skin.sharedMesh.bindposes[0]).lossyScale;

        /// <summary>The bone that carries each piece: the one that moves the mesh nearest the piece's middle. Thread-safe.</summary>
        internal static int[] BonesOf(System.Collections.Generic.List<MeshSlicer.Part.Arrays> cut, Vector3[] skin, BoneWeight[] weights, Vector3 scale)
        {
            var result = new int[cut.Count];
            if (weights.Length != skin.Length) return result;
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 centre = cut[i].Centre;
                int nearest = 0; float best = float.MaxValue;
                for (int v = 0; v < skin.Length; v++)
                {
                    float d = (Vector3.Scale(skin[v], scale) - centre).sqrMagnitude;
                    if (d < best) { best = d; nearest = v; }
                }
                result[i] = weights[nearest].boneIndex0;
            }
            return result;
        }

        internal static CutPieces WithBones(CutPieces cut, (Vector3[] skin, BoneWeight[] weights, Vector3 scale) of)
        {
            if (of.skin != null) cut.bones = BonesOf(cut.arrays, of.skin, of.weights, of.scale);
            return cut;
        }
    }
}
