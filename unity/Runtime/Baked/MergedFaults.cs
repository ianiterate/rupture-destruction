using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>Why a mesh part cannot be drawn in one mesh with others (see <see cref="BakedBuilding.mergeDraws"/>).</summary>
    enum MergedFault
    {
        /// <summary>It can.</summary>
        None,

        /// <summary>The mesh cannot be read by scripts.</summary>
        Unreadable,

        /// <summary>It carries more than one texture coordinate.</summary>
        MoreCoordinates,

        /// <summary>It lacks normals, tangents or a texture coordinate, or carries something else, or in another form than the baker writes.</summary>
        OtherForm,

        /// <summary>It has vertex colours brighter than 1.</summary>
        BrightColours,

        /// <summary>Its material is see-through: such things are sorted one by one, back to front.</summary>
        SeeThrough,
    }

    /// <summary>
    /// Tells which meshes can be merged: those with position, normal, tangent and one texture coordinate as floats in one stream,
    /// and vertex colours or none, as four bytes or as four floats. That is what the baker writes. Anything else is drawn
    /// instanced, because what is left out of a mesh might be seen.
    /// </summary>
    static class MergedFaults
    {
        /// <summary>What is wrong with a mesh, by how it is laid out.</summary>
        /// <param name="data">The mesh's data.</param>
        /// <param name="spare">Its texture coordinates but for the first may be left out: none of its materials reads them.</param>
        /// <returns>None, or why it cannot be merged. (Whether its colours are too bright is not looked at.)</returns>
        internal static MergedFault Of(Mesh.MeshData data, bool spare = false)
        {
            int beyond = 0;
            for (var more = VertexAttribute.TexCoord1; more <= VertexAttribute.TexCoord7; more++)
            {
                if (!data.HasVertexAttribute(more)) continue;
                if (!spare || data.GetVertexAttributeFormat(more) != VertexAttributeFormat.Float32) return MergedFault.MoreCoordinates;
                beyond += data.GetVertexAttributeDimension(more) * sizeof(float);
            }

            int colour = !data.HasVertexAttribute(VertexAttribute.Color) ? 0 : Is(data, VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) ? 4 : Is(data, VertexAttribute.Color, VertexAttributeFormat.Float32, 4) ? 16 : -1;
            bool asBaked = data.vertexBufferCount == 1 && colour >= 0 && data.GetVertexBufferStride(0) == 48 + colour + beyond
                && Is(data, VertexAttribute.Position, VertexAttributeFormat.Float32, 3) && Is(data, VertexAttribute.Normal, VertexAttributeFormat.Float32, 3)
                && Is(data, VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4) && Is(data, VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2);
            return asBaked ? MergedFault.None : MergedFault.OtherForm;
        }

        /// <summary>What is wrong with each part of a mesh.</summary>
        /// <param name="mesh">The mesh.</param>
        /// <returns>For each sub-mesh None, or why it cannot be merged.</returns>
        internal static MergedFault[] Of(Mesh mesh)
        {
            var parts = new MergedFault[mesh.subMeshCount];
            var whole = MergedFault.Unreadable;
            bool wide = false;
            if (mesh.isReadable)
            {
                using var all = Mesh.AcquireReadOnlyMeshData(mesh);
                whole = Of(all[0]);
                wide = whole == MergedFault.None && MergedSource.Of(all[0]).Wide;
            }

            System.Array.Fill(parts, whole);
            if (!wide) return parts;
            var colours = mesh.colors;
            for (int sub = 0; sub < parts.Length; sub++)
            {
                var part = mesh.GetSubMesh(sub);
                for (int i = 0; i < part.vertexCount; i++)
                    if (VertexColours.TooBright(colours[part.firstVertex + i])) { parts[sub] = MergedFault.BrightColours; break; }
            }

            return parts;
        }

        static bool Is(Mesh.MeshData data, VertexAttribute attribute, VertexAttributeFormat format, int dimension) =>
            data.HasVertexAttribute(attribute) && data.GetVertexAttributeDimension(attribute) == dimension && data.GetVertexAttributeFormat(attribute) == format;
    }
}
