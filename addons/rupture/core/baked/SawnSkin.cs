// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>What is drawn of a sawn bit in one material: loose triangles that keep how they were laid out, so that a cut leaves the brickwork as it was.</summary>
    sealed class SawnSkin
    {
        /// <summary>One corner of a triangle.</summary>
        internal struct Corner
        {
            public Vector3 at, normal;
            public Vector4 tangent;
            public Vector2 uv;
        }

        /// <summary>Which of the structure's materials.</summary>
        internal readonly int material;
        /// <summary>Whether it is a surface that only lies on the bit, and closes nothing.</summary>
        internal readonly bool lies;
        /// <summary>Three for every triangle.</summary>
        internal readonly List<Corner> corners;

        /// <summary>Initializes a new instance of the <see cref="SawnSkin"/> class.</summary>
        /// <param name="material">Which of the structure's materials.</param>
        /// <param name="lies">Whether it only lies on the bit.</param>
        /// <param name="room">How many corners it will have, or more.</param>
        internal SawnSkin(int material, bool lies, int room = 0)
        {
            this.material = material;
            this.lies = lies;
            corners = new List<Corner>(room);
        }

        /// <summary>Takes one part of a mesh.</summary>
        /// <param name="from">The mesh.</param>
        /// <param name="sub">Which part.</param>
        /// <param name="to">Where the mesh is, in the building's space.</param>
        internal void Add(RubbleGeometry.Drawn from, int sub, Matrix4x4 to)
        {
            var normalTo = to.inverse.transpose;
            bool mirrored = to.determinant < 0f;
            var triangles = from.triangles[sub];
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                corners.Add(Placed(from, triangles[i], to, normalTo));
                corners.Add(Placed(from, triangles[mirrored ? i + 2 : i + 1], to, normalTo));
                corners.Add(Placed(from, triangles[mirrored ? i + 1 : i + 2], to, normalTo));
            }
        }

        static Corner Placed(RubbleGeometry.Drawn from, int i, Matrix4x4 to, Matrix4x4 normalTo)
        {
            var corner = new Corner { at = to.MultiplyPoint3x4(from.points[i]), normal = Vector3.up, tangent = new Vector4(1f, 0f, 0f, 1f) };
            if (i < from.normals.Length) corner.normal = normalTo.MultiplyVector(from.normals[i]).normalized;
            if (i < from.uvs.Length) corner.uv = from.uvs[i];
            if (i >= from.tangents.Length) return corner;
            Vector3 along = to.MultiplyVector(from.tangents[i]).normalized;
            corner.tangent = new Vector4(along.x, along.y, along.z, from.tangents[i].w);
            return corner;
        }

        /// <summary>What of it is on one side of a plane, or null if nothing is.</summary>
        /// <param name="plane">The plane. The side it faces is kept.</param>
        internal SawnSkin Before(Plane plane)
        {
            var kept = new SawnSkin(material, lies, corners.Count);
            for (int i = 0; i < corners.Count; i += 3)
            {
                Corner a = corners[i], b = corners[i + 1], c = corners[i + 2];
                float da = plane.GetDistanceToPoint(a.at), db = plane.GetDistanceToPoint(b.at), dc = plane.GetDistanceToPoint(c.at);
                if (da <= 0f && db <= 0f && dc <= 0f) continue;
                if (da >= 0f && db >= 0f && dc >= 0f)
                {
                    kept.corners.Add(a); kept.corners.Add(b); kept.corners.Add(c);
                    continue;
                }

                // Turned until its first corner is the one that is alone on its side.
                if (db > 0f == dc > 0f) kept.Clip(a, b, c, new Vector3(da, db, dc));
                else if (da > 0f == dc > 0f) kept.Clip(b, c, a, new Vector3(db, dc, da));
                else kept.Clip(c, a, b, new Vector3(dc, da, db));
            }

            return kept.corners.Count == 0 ? null : kept;
        }

        // (alone: by itself on one side. far: how far each is before the plane.)
        void Clip(Corner alone, Corner next, Corner last, Vector3 far)
        {
            var toNext = Between(alone, next, far.x / (far.x - far.y));
            var toLast = Between(alone, last, far.x / (far.x - far.z));
            if (far.x > 0f)
            {
                corners.Add(alone); corners.Add(toNext); corners.Add(toLast);
                return;
            }

            corners.Add(toNext); corners.Add(next); corners.Add(last);
            corners.Add(toNext); corners.Add(last); corners.Add(toLast);
        }

        static Corner Between(Corner a, Corner b, float share) => new()
        {
            at = Vector3.Lerp(a.at, b.at, share), normal = Vector3.Lerp(a.normal, b.normal, share).normalized,
            tangent = share < 0.5f ? a.tangent : b.tangent, uv = Vector2.Lerp(a.uv, b.uv, share)
        };
    }
}
