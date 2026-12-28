using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Places the parts of a merged mesh on the graphics card: it holds the parts' shapes, is sent only where
    /// the moved ones stand, and writes their corners into the mesh itself. Nothing of the mesh is on the processor.
    /// </summary>
    sealed class MergedCard : IDisposable
    {
        /// <summary>Corners, and corner numbers, one group of threads takes on (as in RuptureMerge.compute).</summary>
        public const int CornersEach = 64, NumbersEach = 96;

        // The most groups one dispatch may have.
        const int MostGroups = 65535;

        static readonly int PoolId = Shader.PropertyToID("_Pool"), PoolIndicesId = Shader.PropertyToID("_PoolIndices"), PoolColoursId = Shader.PropertyToID("_PoolColours"), ColoursId = Shader.PropertyToID("_Colours"), PlacedId = Shader.PropertyToID("_Placed"),
            WorkId = Shader.PropertyToID("_Work"), VerticesId = Shader.PropertyToID("_Vertices"), IndicesId = Shader.PropertyToID("_Indices"), FirstWorkId = Shader.PropertyToID("_FirstWork");

        /// <summary>One part to place: its matrix by columns, and where it comes from and goes to.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct Placed
        {
            public Vector4 a, b, c, at;
            public int poolVertex, vertexCount, vertex, side;
            public int poolIndex, indexCount, index, unused;
        }

        readonly ComputeShader shader;
        readonly int corners, colours, numbers;
        GraphicsBuffer placed, work;

        MergedCard(ComputeShader shader)
        {
            this.shader = shader;
            corners = shader.FindKernel("PlaceVertices");
            colours = shader.FindKernel("PlaceColours");
            numbers = shader.FindKernel("PlaceIndices");
        }

        /// <summary>Whether this machine's graphics card can place parts.</summary>
        public static bool IsPossible
        {
            get
            {
                var card = TryMake();
                card?.Dispose();
                return card != null;
            }
        }

        /// <summary>One for this machine, or null where the graphics card cannot do it: the processor then places the parts.</summary>
        public static MergedCard TryMake()
        {
            if (!SystemInfo.supportsComputeShaders) return null;
            var shader = Resources.Load<ComputeShader>("RuptureMerge");
            if (!shader) return null;
            var card = new MergedCard(shader);
            return shader.IsSupported(card.corners) && shader.IsSupported(card.colours) && shader.IsSupported(card.numbers) ? card : null;
        }

        /// <summary>Places the parts given in a mesh.</summary>
        /// <param name="pool">The parts' shapes.</param>
        /// <param name="parts">The parts to place, and how many.</param>
        /// <param name="groups">The work for each group of threads: the corners first, then the corner numbers.</param>
        /// <param name="counts">How many parts, groups for corners and groups for corner numbers there are.</param>
        /// <param name="into">The mesh.</param>
        public void Place(MergedPool pool, NativeArray<Placed> parts, NativeArray<Vector2Int> groups,
            (int parts, int corners, int numbers) counts, MergedMesh into)
        {
            pool.Send();
            Room(ref placed, counts.parts, Marshal.SizeOf<Placed>());
            Room(ref work, counts.corners + counts.numbers, sizeof(int) * 2);
            placed.SetData(parts, 0, 0, counts.parts);
            work.SetData(groups, 0, 0, counts.corners + counts.numbers);
            shader.SetBuffer(corners, PoolId, pool.CardVertices);
            shader.SetBuffer(corners, VerticesId, into.Vertices);
            Run(corners, 0, counts.corners);
            // (No corner numbers: they are the parts that were there before, in the same order, and in their own colours still.)
            if (counts.numbers == 0) return;
            shader.SetBuffer(numbers, PoolIndicesId, pool.CardIndices);
            shader.SetBuffer(numbers, IndicesId, into.Indices);
            Run(numbers, counts.corners, counts.numbers);
            if (into.Colours == null) return;
            shader.SetBuffer(colours, PoolColoursId, pool.CardColours);
            shader.SetBuffer(colours, ColoursId, into.Colours);
            Run(colours, 0, counts.corners);
        }

        void Run(int kernel, int first, int groups)
        {
            shader.SetBuffer(kernel, PlacedId, placed);
            shader.SetBuffer(kernel, WorkId, work);
            for (int done = 0; done < groups; done += MostGroups)
            {
                shader.SetInt(FirstWorkId, first + done);
                shader.Dispatch(kernel, Mathf.Min(MostGroups, groups - done), 1, 1);
            }
        }

        /// <summary>Makes a buffer on the card hold at least so many. What was in it is lost when it has to grow.</summary>
        /// <returns>Whether it is a new one.</returns>
        public static bool Room(ref GraphicsBuffer buffer, int atLeast, int stride)
        {
            if (buffer != null && buffer.count >= atLeast) return false;
            int size = Mathf.Max(atLeast, buffer != null ? buffer.count * 2 : 256);
            buffer?.Dispose();
            buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, size, stride);
            return true;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            placed?.Dispose();
            work?.Dispose();
            placed = work = null;
        }
    }
}
