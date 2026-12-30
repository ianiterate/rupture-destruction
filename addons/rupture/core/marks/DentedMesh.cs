// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    /// <summary>One mesh in the scene that blows dent: it is drawn as a copy of its own from the first dent on, and as it was made once it is set back.</summary>
    sealed class DentedMesh : IDisposable
    {
        const float Hollow = 0.09f;     // of its cross-section is metal, as long as nobody says how much

        readonly MeshFilter filter;
        readonly BentShape shape;
        readonly Bounds box;
        readonly BentMesh bent;
        MadeMeshes made;

        DentedMesh(MeshFilter filter, Mesh mesh, BentShape was)
        {
            this.filter = filter;
            Straight = mesh;
            Vector3 scale = filter.transform.lossyScale;
            box = Geometry.Scaled(mesh.bounds, scale);
            shape = was?.Copy() ?? new BentShape(box);
            bent = new BentMesh(mesh, scale, shape);
            MadeMeshes.Take(bent.Mesh);
        }

        /// <summary>Makes ready to dent what a mesh filter shows.</summary>
        /// <param name="filter">The mesh filter.</param>
        /// <param name="was">How it is bent already: it was cut from something that was. Null: it is straight.</param>
        /// <returns>Null when its mesh is not there, not readable, or flat in more than one way.</returns>
        internal static DentedMesh Of(MeshFilter filter, BentShape was = null)
        {
            var mesh = filter ? filter.sharedMesh : null;
            return mesh && mesh.isReadable && mesh.vertexCount > 0 && filter.transform.lossyScale.x * filter.transform.lossyScale.y * filter.transform.lossyScale.z != 0f ? new DentedMesh(filter, mesh, was) : null;
        }

        /// <summary>The mesh it was made with.</summary>
        internal Mesh Straight { get; }

        /// <summary>How it is bent, in the object's own space at real size.</summary>
        internal BentShape Shape => shape;

        /// <summary>How long it is, m. (Its shape may be that of something longer, which it was cut from.)</summary>
        internal float Length => box.size[Geometry.Longest(box.size)];

        /// <summary>How many dents are in it.</summary>
        internal int Dents => shape.Dents;

        /// <summary>From its own space at real size to the world.</summary>
        internal Matrix4x4 Frame => Matrix4x4.TRS(filter.transform.position, filter.transform.rotation, Vector3.one);

        /// <summary>How far a point is from its box, m.</summary>
        internal float AwayFrom(Vector3 point) => filter ? Mathf.Sqrt(box.SqrDistance(Frame.inverse.MultiplyPoint3x4(point))) : float.PositiveInfinity;

        /// <summary>A blow lands on it.</summary>
        /// <param name="blow">The blow, in the world.</param>
        /// <param name="metal">What it is made of. Its box and, when that is 0, its cross-section are filled in here.</param>
        internal void Take(SteelGives.Blow blow, SteelGives.Metal metal)
        {
            var back = Frame.inverse;
            blow.at = back.MultiplyPoint3x4(blow.at);
            blow.way = back.MultiplyVector(blow.way);
            TakeOwn(blow, metal);
        }

        /// <summary>The same, told in its own space at real size.</summary>
        /// <param name="blow">The blow.</param>
        /// <param name="metal">What it is made of.</param>
        internal void TakeOwn(SteelGives.Blow blow, SteelGives.Metal metal)
        {
            blow.at = box.ClosestPoint(blow.at);
            metal.box = box;
            int axis = Geometry.Longest(box.size);
            if (metal.section <= 0f) metal.section = box.size[(axis + 1) % 3] * box.size[(axis + 2) % 3] * Hollow;
            SteelGives.Take(shape, blow, metal);
        }

        /// <summary>Shows what was dented since.</summary>
        internal void Follow()
        {
            if (!filter || !shape.IsBent || !bent.Follow()) return;
            if (filter.sharedMesh != bent.Mesh)
            {
                filter.sharedMesh = bent.Mesh;
                // (A copy the game makes of it keeps its dents, also when this one is gone.)
                if (!made) made = MadeMeshes.On(filter.gameObject, bent.Mesh);
            }

            RuptureMarks.Reshaped(filter);
        }

        /// <summary>As it was made.</summary>
        internal void SetBack()
        {
            if (!shape.IsBent) return;
            shape.Straighten();
            if (filter && filter.sharedMesh == bent.Mesh)
            {
                filter.sharedMesh = Straight;
                RuptureMarks.Reshaped(filter);
            }
            else
            {
                bent.Follow();     // (Something else is made of it, and goes back to it.)
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            RubbleGeometry.Forget(bent.Mesh);
            MadeMeshes.Give(bent.Mesh);
        }
    }
}
