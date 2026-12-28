// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>A mesh of its own for something that is bent: a copy of the one it was made with, finer where it bends, that follows a <see cref="BentShape"/>.</summary>
    sealed class BentMesh : IDisposable
    {
        readonly BentShape shape;
        readonly Vector3 scale;
        readonly BentCut cut;
        int shown = -1, folds = -1;

        /// <summary>Initializes a new instance of the <see cref="BentMesh"/> class.</summary>
        /// <param name="mesh">The mesh it was made with. It must be readable.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="shape">How it is bent.</param>
        internal BentMesh(Mesh mesh, Vector3 scale, BentShape shape)
            : this(new BentCut(mesh, scale), scale, shape)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="BentMesh"/> class from one that is cut already.</summary>
        /// <param name="cut">That one, for this alone.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="shape">How it is bent.</param>
        internal BentMesh(BentCut cut, Vector3 scale, BentShape shape)
        {
            this.shape = shape;
            this.scale = scale;
            this.cut = cut;
            Mesh = cut.Make();
        }

        /// <summary>The mesh, in the space of the one it was made with.</summary>
        internal Mesh Mesh { get; private set; }

        /// <summary>Goes up when its points are others: what was laid on them is gone.</summary>
        internal int Refined { get; private set; }

        /// <summary>Brings it to where its shape is now.</summary>
        /// <returns>Whether it changed.</returns>
        internal bool Follow()
        {
            if (shown == shape.Changes) return false;
            shown = shape.Changes;
            if (folds != shape.Folds) Refine();
            Bend();
            RubbleGeometry.Forget(Mesh);
            return true;
        }

        void Refine()
        {
            bool finer = cut.Refine(shape, folds), first = folds < 0;
            folds = shape.Folds;
            if (!finer && !first) return;
            cut.Into(Mesh);
            Refined++;
        }

        void Bend()
        {
            const Allocator Now = Allocator.TempJob;
            int n = Points;
            using var dents = shape.DentsFor(Now);
            using NativeArray<Vector3> from = new(cut.Straight, Now), facing = new(cut.Faced, Now);
            using NativeArray<Vector3> points = new(n, Now, NativeArrayOptions.UninitializedMemory), normals = new(n, Now, NativeArrayOptions.UninitializedMemory), box = new(2, Now);
            new BentJob { curve = shape.Curve, dents = dents, straight = from, faced = facing, scale = scale, points = points, normals = normals, box = box }.Run();
            Mesh.SetVertices(points);
            Mesh.SetNormals(normals);
            Bounds round = default;
            if (n > 0) round.SetMinMax(box[0], box[1]);
            Mesh.bounds = round;
        }

        /// <summary>How much of the bow each of its points takes part in.</summary>
        internal float BellyAt(int point) => shape.Belly(cut.Straight[point]);

        /// <summary>How many points it has.</summary>
        internal int Points => cut.Straight.Length;

        /// <inheritdoc />
        public void Dispose()
        {
            RubbleGeometry.Forget(Mesh);
            Disposal.Destroy(Mesh);
            Mesh = null;
        }
    }
}
