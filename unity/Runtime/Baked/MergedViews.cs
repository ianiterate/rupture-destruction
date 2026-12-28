using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Mesh parts read where they are: in the building's own meshes, which are in memory anyway. Nothing of them is copied, so
    /// this is what the processor merges from (on the web above all, where memory is short).
    /// </summary>
    sealed class MergedViews : MergedShapes
    {
        readonly Dictionary<Mesh, int> numbers = new();

        // (Held for as long as they are read from: that keeps the meshes' data where it is.)
        readonly List<Mesh.MeshDataArray> held = new();
        NativeArray<MergedSource> sources = new(16, Allocator.Persistent);

        /// <summary>Initializes a new instance of the <see cref="MergedViews"/> class.</summary>
        /// <param name="coloured">Whether any of the meshes it will be asked for has vertex colours.</param>
        public MergedViews(bool coloured = false)
            : base(coloured)
        {
        }

        /// <inheritdoc />
        internal override NativeArray<MergedSource> Sources => sources;

        /// <inheritdoc />
        private protected override MergedPart Keep(Mesh mesh, Mesh.MeshData data, MergedPart part)
        {
            if (!numbers.TryGetValue(mesh, out part.source)) numbers[mesh] = part.source = Hold(mesh);
            return part;
        }

        // (The mesh is held, so its data stays where it is for as long as this points at it.)
        int Hold(Mesh mesh)
        {
            int number = held.Count;
            var all = Mesh.AcquireReadOnlyMeshData(mesh);
            held.Add(all);
            Grow(ref sources, number + 1);
            sources[number] = MergedSource.Of(all[0]);
            return number;
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!disposing) return;
            foreach (var one in held) one.Dispose();
            held.Clear();
            numbers.Clear();
            if (sources.IsCreated) sources.Dispose();
            base.Dispose(true);
        }
    }
}
