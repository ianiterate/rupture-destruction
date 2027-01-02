using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>Where loose pieces are, in a small texture that the vertex stage of a shader reads (Shaders/RupturePlaced.hlsl): three texels a piece, the rows of its matrix.</summary>
    sealed class PlacedTable : IDisposable
    {
        const int Across = 64, Texels = 3;      // pieces in a row of the texture, and texels of each (the shader says the same)
        const int FirstRows = 4;
        static readonly int PlacesId = Shader.PropertyToID("_RupturePlaces"), PlacingId = Shader.PropertyToID("_RupturePlacing");

        readonly Stack<int> free = new();
        NativeArray<Vector4> rows = new(Across * Texels * FirstRows, Allocator.Persistent);
        Texture2D texture;
        int taken;
        bool changed;

        /// <summary>Initializes a new instance of the <see cref="PlacedTable"/> class.</summary>
        internal PlacedTable()
        {
            Block.SetFloat(PlacingId, 1f);
            Send();
        }

        /// <summary>What a draw that reads the table is given.</summary>
        internal MaterialPropertyBlock Block { get; } = new();

        /// <summary>Whether this graphics card can read such a table.</summary>
        internal static bool IsPossible => SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat);

        /// <summary>Whether a material's shader reads the table.</summary>
        /// <param name="material">The material.</param>
        /// <returns>True: pieces can be drawn with it that are placed by the graphics card.</returns>
        internal static bool IsReadBy(Material material) => material && material.HasProperty(PlacesId);

        /// <summary>A place for one more piece.</summary>
        /// <returns>Its number.</returns>
        internal int Take()
        {
            int number = free.Count > 0 ? free.Pop() : taken++;
            if (taken * Texels > rows.Length)
            {
                var larger = new NativeArray<Vector4>(rows.Length * 2, Allocator.Persistent);
                NativeArray<Vector4>.Copy(rows, larger, rows.Length);
                rows.Dispose();
                rows = larger;
            }

            return number;
        }

        /// <summary>Says where a piece is.</summary>
        /// <param name="number">Its number.</param>
        /// <param name="at">Its matrix.</param>
        internal void Put(int number, Matrix4x4 at)
        {
            number *= Texels;
            rows[number] = new Vector4(at.m00, at.m01, at.m02, at.m03);
            rows[number + 1] = new Vector4(at.m10, at.m11, at.m12, at.m13);
            rows[number + 2] = new Vector4(at.m20, at.m21, at.m22, at.m23);
            changed = true;
        }

        /// <summary>Where a piece is, as it was said last: for the tests.</summary>
        /// <param name="number">Its number.</param>
        /// <returns>Its matrix.</returns>
        internal Matrix4x4 Of(int number)
        {
            number *= Texels;
            return new Matrix4x4(rows[number], rows[number + 1], rows[number + 2], new Vector4(0f, 0f, 0f, 1f)).transpose;
        }

        /// <summary>Nothing is seen of a piece any more: all its corners are in one point. Its number stays taken as long as there are corners that have it.</summary>
        /// <param name="number">Its number.</param>
        internal void Hide(int number) => Put(number, Matrix4x4.zero);

        /// <summary>No corner has this number any more: it is for the next piece.</summary>
        /// <param name="number">The number.</param>
        internal void Give(int number) => free.Push(number);

        /// <summary>Hands the table to the graphics card, if anything in it changed.</summary>
        internal void Send()
        {
            int height = rows.Length / (Across * Texels);
            if (!texture || texture.height != height)
            {
                Disposal.Destroy(texture);
                texture = new Texture2D(Across * Texels, height, TextureFormat.RGBAFloat, false, true) { name = "Rupture places", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                Block.SetTexture(PlacesId, texture);
                changed = true;
            }

            if (!changed) return;
            texture.SetPixelData(rows, 0);
            texture.Apply(false, false);
            changed = false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Disposal.Drop(ref texture);
            if (rows.IsCreated) rows.Dispose();
        }
    }
}
