using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// A mesh that lives on the graphics card only and is written there in place, with its buffers. Making a
    /// large one takes long enough to see, so one that is given back is kept for whoever needs one next: the
    /// building struck next, most often. Its corners' colours, where a building has any, lie in a buffer beside the rest: a piece
    /// that moves does not change colour, so they are written only when other pieces are drawn, and other buildings pay nothing.
    /// </summary>
    sealed class MergedMesh
    {
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        // (Unity asks for them in this order, whichever buffer they are in.)
        static readonly VertexAttributeDescriptor[] ColouredLayout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        // The most the corners of the spare ones may take together: 64 MB, or 8 where there is no compute shader, as on the web.
        static int MostSpare => (SystemInfo.supportsComputeShaders ? 64 : 8) * 1024 * 1024;

        /// <summary>
        /// The most corners and corner numbers one is made for, but for a part that has more by itself. What there is more than that goes on
        /// in another mesh: one for all of a tower's rubble would be 50 MB, and making it holds up a frame for 5 ms.
        /// </summary>
        public const int Corners = 1 << 18, Numbers = Corners + (Corners / 2);

        /// <summary>So many times the corners that are needed are too many where all of a mesh is written each time.</summary>
        internal const int FarTooLarge = 4;

        static readonly List<MergedMesh> spare = new();
        static int spareBytes, aheadIn = -1;     // (aheadIn: the frame in which one was made ahead)

        public Mesh Mesh { get; private set; }

        public GraphicsBuffer Vertices { get; private set; }

        /// <summary>The colours of its corners, four bytes each, or null: it has none.</summary>
        public GraphicsBuffer Colours { get; private set; }

        public GraphicsBuffer Indices { get; private set; }

        /// <summary>How many corners and corner numbers it has room for.</summary>
        public int VertexRoom { get; private set; }

        public int IndexRoom { get; private set; }

        int Bytes => VertexRoom * (Colours != null ? 52 : 48);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            ClearSpare();
            aheadIn = -1;
        }

        /// <summary>One with room for at least so much: a spare one if one fits, or a new one.</summary>
        /// <param name="vertices">How many corners.</param>
        /// <param name="indices">How many corner numbers.</param>
        /// <param name="coloured">Whether its corners have colours.</param>
        /// <param name="grows">Whether more is to be expected: a new one then has twice the room, as far as one goes.</param>
        /// <param name="snug">Of the spare ones the smallest that fits, and none far too large: for where all of it is written each time. Otherwise the largest: it lasts longest.</param>
        /// <returns>The mesh.</returns>
        public static MergedMesh Take(int vertices, int indices, bool coloured, bool grows = true, bool snug = false)
        {
            MergedMesh best = null;
            foreach (var m in spare)
            {
                if (m.Colours != null != coloured || m.VertexRoom < vertices || m.IndexRoom < indices || (snug && m.VertexRoom > vertices * FarTooLarge)) continue;
                if (best == null || (snug ? m.VertexRoom < best.VertexRoom : m.VertexRoom > best.VertexRoom)) best = m;
            }

            if (best == null) return grows ? new MergedMesh(Twice(vertices, Corners), Twice(indices, Numbers), coloured) : new MergedMesh(vertices, indices, coloured);
            spare.Remove(best);
            spareBytes -= best.Bytes;
            return best;
        }

        /// <summary>One for a mesh that is nearly full, before it is needed, with twice the room as far as one goes. Null: one was made in this frame already, ask again in the next.</summary>
        /// <param name="vertices">How many corners there are now.</param>
        /// <param name="indices">How many corner numbers.</param>
        /// <param name="coloured">Whether its corners have colours.</param>
        public static MergedMesh Ahead(int vertices, int indices, bool coloured)
        {
            if (aheadIn == Time.frameCount) return null;
            aheadIn = Time.frameCount;
            return Take(Twice(vertices, Corners), Twice(indices, Numbers), coloured, false);
        }

        static int Twice(int count, int most) => Mathf.Max(count, Mathf.Min(count * 2, most));

        /// <summary>Hands one back.</summary>
        public static void Give(MergedMesh mesh)
        {
            if (mesh == null) return;
            if (!Application.isPlaying || !mesh.Mesh || spareBytes + mesh.Bytes > MostSpare)
            {
                mesh.Free();
                return;
            }
            spare.Add(mesh);
            spareBytes += mesh.Bytes;
        }

        /// <summary>Gives back the memory of the spare ones: when the last building goes.</summary>
        public static void ClearSpare()
        {
            foreach (var m in spare) m.Free();
            spare.Clear();
            spareBytes = 0;
        }

        MergedMesh(int vertices, int indices, bool coloured)
        {
            VertexRoom = vertices;
            IndexRoom = indices;
            Mesh = new Mesh { name = "Rupture merged pieces", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            if (SystemInfo.supportsComputeShaders)
            {
                // Raw, so that a compute shader may write there.
                Mesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
                Mesh.indexBufferTarget |= GraphicsBuffer.Target.Raw;
            }
            Mesh.SetVertexBufferParams(vertices, coloured ? ColouredLayout : Layout);
            Mesh.SetIndexBufferParams(indices, IndexFormat.UInt32);
            Mesh.subMeshCount = 1;
            Mesh.UploadMeshData(true);
            Vertices = Mesh.GetVertexBuffer(0);
            if (coloured) Colours = Mesh.GetVertexBuffer(1);
            Indices = Mesh.GetIndexBuffer();
        }

        void Free()
        {
            Vertices?.Dispose();
            Colours?.Dispose();
            Indices?.Dispose();
            Vertices = Colours = Indices = null;
            Disposal.Destroy(Mesh);
            Mesh = null;
        }
    }
}
