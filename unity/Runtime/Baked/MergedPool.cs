using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// Mesh parts copied into one place, once, for the graphics card, which merges them there. Only parts
    /// that came loose are copied, so a building that stands costs nothing here.
    /// </summary>
    sealed class MergedPool : MergedShapes
    {
        const int Stride = 48;
        NativeArray<MergedVertex> vertices;
        NativeArray<Color32> colours;       // of the same corners, only where the building has any
        NativeArray<int> indices;
        NativeArray<MergedSource> source = new(1, Allocator.Persistent);
        int vertexCount, indexCount;
        GraphicsBuffer cardVertices, cardColours, cardIndices;
        int sentVertices, sentIndices;

        /// <summary>Initializes a new instance of the <see cref="MergedPool"/> class.</summary>
        /// <param name="corners">The most corners it will be asked for. Reserved at once (memory is only taken as it fills), because growing in the middle of a collapse copies all of it and makes a slow frame.</param>
        /// <param name="numbers">The most corner numbers it will be asked for.</param>
        /// <param name="coloured">Whether any of the meshes it will be asked for has vertex colours.</param>
        public MergedPool(int corners = 4096, int numbers = 8192, bool coloured = false)
            : base(coloured)
        {
            Grow(ref vertices, Mathf.Max(64, corners));
            colours = new NativeArray<Color32>(coloured ? Mathf.Max(64, corners) : 0, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            Grow(ref indices, Mathf.Max(64, numbers));
        }

        /// <inheritdoc />
#pragma warning disable S6640 // Its own arrays, asked for anew each time: they move only when a part is added.
        internal override unsafe NativeArray<MergedSource> Sources
#pragma warning restore S6640
        {
            get
            {
                source[0] = MergedSource.Of((MergedVertex*)vertices.GetUnsafeReadOnlyPtr(), Coloured ? (Color32*)colours.GetUnsafeReadOnlyPtr() : null, (int*)indices.GetUnsafeReadOnlyPtr());
                return source;
            }
        }

        /// <summary>The corners and corner numbers on the graphics card, as of the last <see cref="Send"/>.</summary>
        public GraphicsBuffer CardVertices => cardVertices;

        /// <summary>The colours of those corners, or null where the building has none.</summary>
        public GraphicsBuffer CardColours => cardColours;

        public GraphicsBuffer CardIndices => cardIndices;

        /// <summary>Sends the graphics card the parts it does not have yet.</summary>
        public void Send()
        {
            if (MergedCard.Room(ref cardVertices, vertices.Length, Stride)) sentVertices = 0;
            if (Coloured && MergedCard.Room(ref cardColours, colours.Length, sizeof(int))) sentVertices = 0;
            if (MergedCard.Room(ref cardIndices, indices.Length, sizeof(int))) sentIndices = 0;
            if (sentVertices < vertexCount) cardVertices.SetData(vertices, sentVertices, sentVertices, vertexCount - sentVertices);
            if (Coloured && sentVertices < vertexCount) cardColours.SetData(colours, sentVertices, sentVertices, vertexCount - sentVertices);
            if (sentIndices < indexCount) cardIndices.SetData(indices, sentIndices, sentIndices, indexCount - sentIndices);
            sentVertices = vertexCount;
            sentIndices = indexCount;
        }

        /// <inheritdoc />
        private protected override MergedPart Keep(Mesh mesh, Mesh.MeshData data, MergedPart part)
        {
            Grow(ref vertices, vertexCount + part.vertexCount);
            Grow(ref indices, indexCount + part.indexCount);
            if (Coloured) Grow(ref colours, vertexCount + part.vertexCount);
            new CornersJob
            {
                from = MergedSource.Of(data), first = part.vertex, to = vertices.GetSubArray(vertexCount, part.vertexCount),
                colours = Coloured ? colours.GetSubArray(vertexCount, part.vertexCount) : colours,
            }.Run();
            var to = indices.GetSubArray(indexCount, part.indexCount);
            if (data.indexFormat == IndexFormat.UInt16) new NumbersJob16 { from = data.GetIndexData<ushort>().GetSubArray(part.index, part.indexCount), shift = part.shift, to = to }.Run();
            else new NumbersJob32 { from = data.GetIndexData<int>().GetSubArray(part.index, part.indexCount), shift = part.shift, to = to }.Run();
            part.vertex = vertexCount;
            part.index = indexCount;
            part.shift = 0;
            vertexCount += part.vertexCount;
            indexCount += part.indexCount;
            return part;
        }

        // Copies corners, and their colours where there is an array for them.
        [BurstCompile]
        struct CornersJob : IJob
        {
            public MergedSource from;
            public int first;
            [WriteOnly] public NativeArray<MergedVertex> to;
            [WriteOnly] public NativeArray<Color32> colours;

            public void Execute()
            {
                for (int i = 0; i < to.Length; i++) to[i] = from.Corner(first + i);
                for (int i = 0; i < colours.Length; i++) colours[i] = from.Colour(first + i);
            }
        }

        // Copies corner numbers, counted from the first corner of their own part.
        [BurstCompile]
        struct NumbersJob16 : IJob
        {
            [ReadOnly] public NativeArray<ushort> from;
            public int shift;
            [WriteOnly] public NativeArray<int> to;

            public void Execute()
            {
                for (int i = 0; i < to.Length; i++) to[i] = from[i] + shift;
            }
        }

        // The same from numbers of 32 bits.
        [BurstCompile]
        struct NumbersJob32 : IJob
        {
            [ReadOnly] public NativeArray<int> from;
            public int shift;
            [WriteOnly] public NativeArray<int> to;

            public void Execute()
            {
                for (int i = 0; i < to.Length; i++) to[i] = from[i] + shift;
            }
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!disposing) return;
            if (vertices.IsCreated) vertices.Dispose();
            if (colours.IsCreated) colours.Dispose();
            if (indices.IsCreated) indices.Dispose();
            if (source.IsCreated) source.Dispose();
            cardVertices?.Dispose();
            cardColours?.Dispose();
            cardIndices?.Dispose();
            cardVertices = cardColours = cardIndices = null;
            base.Dispose(true);
        }
    }
}
