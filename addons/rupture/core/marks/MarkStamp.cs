// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Where a mark is pressed onto a surface: a flat box, as the matrix from the box to the space it is told in. In the box the
    /// mark's picture lies across x and y from -1 to 1, and z is the way the surface faces. It can be told again in any other
    /// space, so the pieces of what bore a mark get their shares of it.
    /// </summary>
    readonly struct MarkStamp
    {
        const float Deep = 0.6f;            // how far it reaches in and out, as a share of half its width
        const float Shallowest = 0.03f;     // m
        const float Near = 0.7f;            // of both their halves: marks as near as this lie on each other

        /// <summary>From the box to the space it is told in.</summary>
        internal readonly Matrix4x4 box;

        MarkStamp(Matrix4x4 box) => this.box = box;

        /// <summary>A mark of a size at a point of a surface.</summary>
        /// <param name="point">Where.</param>
        /// <param name="normal">The way the surface faces.</param>
        /// <param name="across">What runs along the width of the picture, as far as the surface lets it. Zero: anything.</param>
        /// <param name="size">How wide the picture is, m.</param>
        /// <returns>The stamp, in the space of the point.</returns>
        internal static MarkStamp At(Vector3 point, Vector3 normal, Vector3 across, float size)
        {
            normal = normal.normalized;
            across = Along(normal, across);
            Vector3 up = Vector3.Cross(normal, across);
            float half = size * 0.5f, deep = Mathf.Max(half * Deep, Shallowest);
            return new MarkStamp(new Matrix4x4(across * half, up * half, normal * deep, new Vector4(point.x, point.y, point.z, 1f)));
        }

        /// <summary>A direction as far as a surface lets it run. (Where it stands straight on the surface: any that does run in it.)</summary>
        /// <param name="normal">The way the surface faces.</param>
        /// <param name="way">The direction.</param>
        /// <returns>1 m long.</returns>
        internal static Vector3 Along(Vector3 normal, Vector3 way)
        {
            way = way.normalized;
            way -= normal * Vector3.Dot(way, normal);
            return way.sqrMagnitude > 1e-4f ? way.normalized : Geometry.Sideways(normal).u;
        }

        /// <summary>The same stamp in another space.</summary>
        /// <param name="to">From the space it is told in to the other.</param>
        internal MarkStamp In(Matrix4x4 to) => new(to * box);

        /// <summary>The same stamp reaching this much further in and out, m: for a surface that lies away from where it was struck.</summary>
        internal MarkStamp Deeper(float by)
        {
            var deeper = box;
            deeper.SetColumn(2, box.GetColumn(2) + (Vector4)(Outward * by));
            return new MarkStamp(deeper);
        }

        /// <summary>Whether it lies on another one that is told in the same space.</summary>
        internal bool LiesOn(in MarkStamp other)
        {
            float reach = (((Vector3)box.GetColumn(0)).magnitude + ((Vector3)other.box.GetColumn(0)).magnitude) * Near;
            return ((Vector3)box.GetColumn(3) - (Vector3)other.box.GetColumn(3)).sqrMagnitude < reach * reach;
        }

        /// <summary>The box round it, in the space it is told in.</summary>
        internal Bounds Round => Geometry.Across(new Bounds(Vector3.zero, Vector3.one * 2f), box);

        /// <summary>The way the surface faces there.</summary>
        internal Vector3 Outward => ((Vector3)box.GetColumn(2)).normalized;
    }
}
