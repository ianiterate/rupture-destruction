using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>A part of a loose piece, as it is drawn from a <see cref="PlacedPage"/>.</summary>
    sealed class PlacedPiece
    {
        /// <summary>Its number in the table, and in which gathering it was there last.</summary>
        internal int number, seen;

        internal long thing, key;
        internal MergedPart part;
        internal Matrix4x4 at;
        internal bool mirrored;

        /// <summary>The middle of it where it stands now, and how far it reaches from there.</summary>
        internal Vector3 middle;
        internal float reach;

        /// <summary>Which pieces it is drawn with; the page it is in, or null as long as it is in none; and where it is in there.</summary>
        internal PlacedGroup group;
        internal PlacedPage page;
        internal int inPage;

        /// <summary>Which came after it the last time: most often the same one again.</summary>
        internal PlacedPiece next;
    }

    /// <summary>What is drawn in one material, with or without a shadow.</summary>
    sealed class PlacedGroup
    {
        internal readonly List<PlacedPage> pages = new();

        /// <summary>The pieces that are not in a page yet.</summary>
        internal readonly List<PlacedPiece> fresh = new();
        internal int material;
        internal bool shadow;
    }

    /// <summary>
    /// The shapes of some loose pieces in one mesh, written once and then left alone on the graphics card. Each corner has the number of its piece, by which the vertex stage finds its place.
    /// </summary>
    sealed class PlacedPage
    {
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        // (Unity asks for them in this order, whichever buffer they are in.)
        static readonly VertexAttributeDescriptor[] layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new(VertexAttribute.TexCoord7, VertexAttributeFormat.Float32, 1, 1),
        };

        readonly List<PlacedPiece> pieces = new();
        readonly List<int> left = new();        // the numbers of those that left, which their corners still have
        int numbers;
        bool moved;

        internal Mesh Mesh { get; private set; }

        /// <summary>How many corners there are in it, and how many of those are of pieces that are still there.</summary>
        internal int Corners { get; private set; }

        internal int Live { get; private set; }

        internal IReadOnlyList<PlacedPiece> Pieces => pieces;

        /// <summary>One more piece, before it is written.</summary>
        /// <param name="piece">The piece.</param>
        internal void Add(PlacedPiece piece)
        {
            piece.page = this;
            piece.inPage = pieces.Count;
            pieces.Add(piece);
            Corners += piece.part.vertexCount;
            Live = Corners;
            numbers += piece.part.indexCount;
        }

        /// <summary>A piece is not there any more. Its corners stay until the page goes.</summary>
        /// <param name="piece">The piece.</param>
        internal void Leave(PlacedPiece piece)
        {
            var last = pieces[^1];
            pieces[piece.inPage] = last;
            last.inPage = piece.inPage;
            pieces.RemoveAt(pieces.Count - 1);
            left.Add(piece.number);
            Live -= piece.part.vertexCount;
            moved = true;
        }

        /// <summary>A piece of it is somewhere else now.</summary>
        internal void Moved() => moved = true;

        /// <summary>The page goes. Its pieces are for the caller to put elsewhere.</summary>
        /// <param name="table">Where the numbers of those that left go back to.</param>
        internal void Drop(PlacedTable table)
        {
            foreach (int number in left) table.Give(number);
            left.Clear();
            Disposal.Destroy(Mesh);
            Mesh = null;
        }

        /// <summary>Writes the meshes of new pages, all in one go.</summary>
        /// <param name="pages">The pages.</param>
        /// <param name="shapes">Where the parts are read from.</param>
        internal static void Write(List<PlacedPage> pages, MergedShapes shapes)
        {
            if (pages.Count == 0) return;
            var all = Mesh.AllocateWritableMeshData(pages.Count);
            var meshes = new Mesh[pages.Count];
            for (int i = 0; i < meshes.Length; i++)
            {
                pages[i].Fill(all[i], shapes);
                meshes[i] = pages[i].Mesh = new Mesh { name = "Rupture placed pieces", hideFlags = HideFlags.HideAndDontSave };
            }

            Mesh.ApplyAndDisposeWritableMeshData(all, meshes, Quiet);
            foreach (var mesh in meshes) mesh.UploadMeshData(true);
        }

        void Fill(Mesh.MeshData data, MergedShapes shapes)
        {
            using var entries = new NativeArray<Entry>(pieces.Count, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var to = entries;
            int vertex = 0, index = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                to[i] = new Entry { part = piece.part, vertex = vertex, index = index, piece = piece.number + 1, mirrored = piece.mirrored };
                vertex += piece.part.vertexCount;
                index += piece.part.indexCount;
            }

            data.SetVertexBufferParams(Corners, layout);
            data.SetIndexBufferParams(numbers, IndexFormat.UInt16);
            new CopyJob
            {
                entries = entries, sources = shapes.Sources, coloured = shapes.Coloured,
                vertices = data.GetVertexData<MergedVertex>(), beside = data.GetVertexData<Beside>(1), indices = data.GetIndexData<ushort>(),
            }.Run(entries.Length);
            data.subMeshCount = 1;
            data.SetSubMesh(0, new SubMeshDescriptor(0, numbers) { firstVertex = 0, vertexCount = Corners }, Quiet);
            moved = true;
        }

        /// <summary>Puts the mesh's box round where the pieces are, if one of them moved.</summary>
        internal void Box()
        {
            if (!moved) return;
            moved = false;
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            foreach (var piece in pieces)
            {
                var (at, r) = (piece.middle, piece.reach);
                low = new Vector3(Mathf.Min(low.x, at.x - r), Mathf.Min(low.y, at.y - r), Mathf.Min(low.z, at.z - r));
                high = new Vector3(Mathf.Max(high.x, at.x + r), Mathf.Max(high.y, at.y + r), Mathf.Max(high.z, at.z + r));
            }

            var bounds = default(Bounds);
            bounds.SetMinMax(low, high);
            Mesh.bounds = bounds;
        }

        struct Beside
        {
            public Color32 colour;
            public float piece;
        }

        struct Entry
        {
            public MergedPart part;
            public int vertex, index, piece;
            public bool mirrored;
        }

        // Copies each part as it is in its own mesh, with its colours and its piece's number, and its corner numbers counted from its place in this one.
        [BurstCompile]
        struct CopyJob : IJobFor
        {
            [ReadOnly] public NativeArray<Entry> entries;
            [ReadOnly] public NativeArray<MergedSource> sources;

            // (The three are of one mesh, which is one thing to Unity's safety check.)
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<MergedVertex> vertices;
            [NativeDisableParallelForRestriction, NativeDisableContainerSafetyRestriction, WriteOnly] public NativeArray<Beside> beside;
            [NativeDisableParallelForRestriction, NativeDisableContainerSafetyRestriction, WriteOnly] public NativeArray<ushort> indices;
            public bool coloured;

            public void Execute(int index)
            {
                var e = entries[index];
                var from = sources[e.part.source];
                for (int k = 0; k < e.part.vertexCount; k++)
                {
                    vertices[e.vertex + k] = from.Corner(e.part.vertex + k);
                    beside[e.vertex + k] = new Beside { colour = coloured ? from.Colour(e.part.vertex + k) : new Color32(255, 255, 255, 255), piece = e.piece };
                }

                int shift = e.part.shift + e.vertex;
                // A mirrored part is wound the other way round, or it would be drawn inside out.
                for (int k = 0; k < e.part.indexCount; k += 3)
                {
                    int i0 = from.Number(e.part.index + k) + shift, i1 = from.Number(e.part.index + k + 1) + shift, i2 = from.Number(e.part.index + k + 2) + shift;
                    indices[e.index + k] = (ushort)i0;
                    indices[e.index + k + 1] = (ushort)(e.mirrored ? i2 : i1);
                    indices[e.index + k + 2] = (ushort)(e.mirrored ? i1 : i2);
                }
            }
        }
    }
}
