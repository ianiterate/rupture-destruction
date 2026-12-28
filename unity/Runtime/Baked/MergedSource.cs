using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>One corner of a merged mesh: what the baker's meshes carry, and nothing else. (Its colour, where a building has any, lies beside it: see <see cref="MergedMesh"/>.)</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct MergedVertex
    {
        public Vector3 position, normal;
        public Vector4 tangent;
        public Vector2 uv;
    }

    /// <summary>Memory that parts are read from by a job: a mesh as the baker writes them, with or without colours, or a <see cref="MergedPool"/>.</summary>
#pragma warning disable S6640 // Where a mesh's data lies: a list of arrays cannot be handed to a job, and a copy of them is what this saves.
    unsafe struct MergedSource
#pragma warning restore S6640
    {
        // Corner after corner: position, normal and tangent lead, and the texture coordinate is so many bytes in.
        [NativeDisableUnsafePtrRestriction] byte* corners;
        int stride, uv;

        // Their colours, each so many bytes after the one before. Null: it has none, and is white.
        [NativeDisableUnsafePtrRestriction] byte* colours;
        int colourStride;

        // 1: a colour is four floats, as pieces were baked once, and not four bytes.
        byte wide;

        [NativeDisableUnsafePtrRestriction] void* indices;

        // 1: its corner numbers are of 16 bits.
        byte small;

        /// <summary>Whether its colours can be too bright for four bytes.</summary>
        public readonly bool Wide => wide != 0;

        /// <summary>What is in a mesh. It is sound (see <see cref="MergedFaults"/>), and stays held for as long as this is read.</summary>
        /// <param name="data">The mesh's data.</param>
        /// <returns>Where it can be read.</returns>
        public static MergedSource Of(Mesh.MeshData data)
        {
            byte* first = (byte*)data.GetVertexData<byte>(0).GetUnsafeReadOnlyPtr();
            var made = new MergedSource
            {
                corners = first, stride = data.GetVertexBufferStride(0), uv = data.GetVertexAttributeOffset(VertexAttribute.TexCoord0),
                small = (byte)(data.indexFormat == IndexFormat.UInt16 ? 1 : 0),
            };
            made.indices = made.small != 0 ? data.GetIndexData<ushort>().GetUnsafeReadOnlyPtr() : data.GetIndexData<int>().GetUnsafeReadOnlyPtr();
            if (!data.HasVertexAttribute(VertexAttribute.Color)) return made;
            made.colours = first + data.GetVertexAttributeOffset(VertexAttribute.Color);
            made.colourStride = made.stride;
            made.wide = (byte)(data.GetVertexAttributeFormat(VertexAttribute.Color) == VertexAttributeFormat.Float32 ? 1 : 0);
            return made;
        }

        /// <summary>Corners, colours and corner numbers that lie in arrays of their own.</summary>
        /// <param name="corners">The corners.</param>
        /// <param name="colours">Their colours, or null.</param>
        /// <param name="indices">The corner numbers.</param>
        /// <returns>Where they can be read.</returns>
        public static MergedSource Of(MergedVertex* corners, Color32* colours, int* indices) => new()
        {
            corners = (byte*)corners, stride = sizeof(MergedVertex), uv = sizeof(MergedVertex) - sizeof(Vector2),
            colours = (byte*)colours, colourStride = sizeof(Color32), indices = indices,
        };

        public readonly int Number(int i) => small != 0 ? ((ushort*)indices)[i] : ((int*)indices)[i];

        public readonly Vector3 Position(int i) => *(Vector3*)(corners + ((long)i * stride));

        public readonly MergedVertex Corner(int i)
        {
            byte* at = corners + ((long)i * stride);
            var corner = *(MergedVertex*)at;
            corner.uv = *(Vector2*)(at + uv);
            return corner;
        }

        public readonly Color32 Colour(int i)
        {
            if (colours == null) return new Color32(255, 255, 255, 255);
            byte* at = colours + ((long)i * colourStride);
            return wide != 0 ? VertexColours.InBytes(*(Color*)at) : *(Color32*)at;
        }

        /// <summary>Whether a colour is too bright for four bytes. Only of one that is <see cref="Wide"/>.</summary>
        public readonly bool TooBright(int i) => VertexColours.TooBright(*(Color*)(colours + ((long)i * colourStride)));
    }
}
