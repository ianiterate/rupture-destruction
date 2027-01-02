using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Whether a mesh's further texture coordinates can be left out of a merged one, because no material on it reads them. Models have a second set for
    /// baked light on what never moves, and so has Unity's own cube: nothing a loose piece needs. Known only of the shaders that come with Unity.
    /// </summary>
    static class MergedCoordinates
    {
        enum Reads { Unknown, Never, BuiltIn, Hdrp }

        static readonly int detail = Shader.PropertyToID("_UVSec"), hdBase = Shader.PropertyToID("_UVBase"), hdDetail = Shader.PropertyToID("_UVDetail"), hdGlow = Shader.PropertyToID("_UVEmissive");
        static readonly Dictionary<Shader, Reads> known = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => known.Clear();

        /// <summary>Whether a mesh has more than one set.</summary>
        internal static bool On(Mesh mesh)
        {
            for (var more = VertexAttribute.TexCoord1; more <= VertexAttribute.TexCoord7; more++)
                if (mesh.HasVertexAttribute(more)) return true;
            return false;
        }

        /// <summary>Whether a material does without all but the first.</summary>
        internal static bool AreFor(Material material)
        {
            var shader = material.shader;
            if (!known.TryGetValue(shader, out var reads)) known[shader] = reads = Of(shader.name);
            return reads switch
            {
                Reads.Never => true,
                Reads.BuiltIn => IsFirst(material, detail),
                Reads.Hdrp => IsFirst(material, hdBase) && IsFirst(material, hdDetail) && IsFirst(material, hdGlow),
                _ => false,
            };
        }

        static Reads Of(string shader) => shader switch
        {
            "Universal Render Pipeline/Lit" or "Universal Render Pipeline/Simple Lit" or "Universal Render Pipeline/Complex Lit" or "Universal Render Pipeline/Unlit" => Reads.Never,
            "Standard" or "Standard (Specular setup)" => Reads.BuiltIn,
            "HDRP/Lit" => Reads.Hdrp,
            _ => Reads.Unknown,
        };

        static bool IsFirst(Material material, int setting) => !material.HasProperty(setting) || material.GetFloat(setting) < 0.5f;
    }
}
