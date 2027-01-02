using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>Where one mesh part lies among the shapes. A count of zero: it cannot be merged.</summary>
    struct MergedPart
    {
        /// <summary>Which source it is read from, and where its first corner and first corner number are in there.</summary>
        public int source, vertex, index;

        /// <summary>How many corners and corner numbers it has, and what makes a number of the source one that counts from the part's first corner.</summary>
        public int vertexCount, indexCount, shift;

        /// <summary>Which of the boxes is round it. (The box itself is not here: a part is copied for every piece in every frame.)</summary>
        public int box;
    }

    /// <summary>The mesh parts a building has drawn merged so far, and where jobs can read them.</summary>
    abstract class MergedShapes : IDisposable
    {
        readonly Dictionary<long, MergedPart> parts = new();
        NativeArray<Bounds> boxes = new(64, Allocator.Persistent);
        NativeArray<MergedPart> scanned = new(1, Allocator.Persistent);

        /// <summary>Initializes a new instance of the <see cref="MergedShapes"/> class.</summary>
        /// <param name="coloured">Whether any of the meshes it will be asked for has vertex colours.</param>
        private protected MergedShapes(bool coloured) => Coloured = coloured;

        /// <summary>Whether what is merged carries a colour for each corner. Parts that have none are white then, as they are drawn alone.</summary>
        internal bool Coloured { get; }

        /// <summary>The boxes round the parts' shapes.</summary>
        internal NativeArray<Bounds> Boxes => boxes;

        /// <summary>What the parts are read from, by their number: good until another part is asked for.</summary>
        internal abstract NativeArray<MergedSource> Sources { get; }

        /// <summary>The part of a mesh under a number of the caller's own, looked up in the mesh the first time it is asked for.</summary>
        /// <param name="key">That number.</param>
        /// <param name="mesh">The mesh.</param>
        /// <param name="sub">Which of its sub-meshes.</param>
        /// <param name="spare">Its texture coordinates but for the first may be left out (see <see cref="MergedCoordinates"/>).</param>
        /// <returns>Where it is. Nothing in it: it cannot be merged.</returns>
        internal MergedPart Find(long key, Mesh mesh, int sub, bool spare = false)
        {
            if (parts.TryGetValue(key, out var part)) return part;
            part = Look(mesh, sub, spare);
            parts[key] = part;
            return part;
        }

        /// <summary>Takes in a part that was found to be sound.</summary>
        /// <param name="mesh">The mesh it is of.</param>
        /// <param name="data">What is in the mesh.</param>
        /// <param name="part">Where it lies in the mesh.</param>
        /// <returns>Where jobs can read it.</returns>
        private protected abstract MergedPart Keep(Mesh mesh, Mesh.MeshData data, MergedPart part);

        MergedPart Look(Mesh mesh, int sub, bool spare)
        {
            if (!mesh || !mesh.isReadable || sub >= mesh.subMeshCount) return default;
            using var all = Mesh.AcquireReadOnlyMeshData(mesh);
            var data = all[0];
            if (MergedFaults.Of(data, spare) != MergedFault.None) return default;
            var descriptor = data.GetSubMesh(sub);
            if (descriptor.topology != MeshTopology.Triangles || descriptor.indexCount == 0) return default;
            Grow(ref boxes, parts.Count + 1);
            new ScanJob
            {
                from = MergedSource.Of(data), corners = data.vertexCount,
                start = descriptor.indexStart, count = descriptor.indexCount, baseVertex = descriptor.baseVertex, boxes = boxes, box = parts.Count, found = scanned,
            }.Run();
            return scanned[0].indexCount == 0 ? default : Keep(mesh, data, scanned[0]);
        }

        // Finds the corners one mesh part uses, and the box round them. A collapse meets hundreds of new shapes in one frame,
        // so this is compiled: as plain script it made that frame stutter.
        [BurstCompile]
        struct ScanJob : IJob
        {
            public MergedSource from;
            public int corners, start, count, baseVertex, box;
            [WriteOnly] public NativeArray<Bounds> boxes;
            [WriteOnly] public NativeArray<MergedPart> found;     // nothing in it: the part cannot be merged

            public void Execute()
            {
                found[0] = default;
                int low = int.MaxValue, high = -1;
                for (int i = 0; i < count; i++)
                {
                    int corner = from.Number(start + i) + baseVertex;
                    low = Mathf.Min(low, corner);
                    high = Mathf.Max(high, corner);
                }
                if (low < 0 || high >= corners) return;
                Vector3 min = from.Position(low), max = min;
                for (int i = low; i <= high; i++)
                {
                    if (from.Wide && from.TooBright(i)) return;
                    var at = from.Position(i);
                    min = Vector3.Min(min, at);
                    max = Vector3.Max(max, at);
                }
                boxes[box] = new Bounds((min + max) * 0.5f, max - min);
                found[0] = new MergedPart { vertex = low, vertexCount = high - low + 1, index = start, indexCount = count, shift = baseVertex - low, box = box };
            }
        }

        /// <summary>Makes room for at least so many, keeping what is there.</summary>
        /// <typeparam name="T">What the array holds.</typeparam>
        internal static void Grow<T>(ref NativeArray<T> array, int atLeast)
            where T : struct
        {
            if (array.IsCreated && array.Length >= atLeast) return;
            var larger = new NativeArray<T>(Mathf.Max(atLeast, array.IsCreated ? array.Length * 2 : 64), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            if (array.IsCreated)
            {
                NativeArray<T>.Copy(array, larger, array.Length);
                array.Dispose();
            }
            array = larger;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Lets go of all memory.</summary>
        /// <param name="disposing">False: the rest is gone already.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing) return;
            if (boxes.IsCreated) boxes.Dispose();
            if (scanned.IsCreated) scanned.Dispose();
        }
    }
}
