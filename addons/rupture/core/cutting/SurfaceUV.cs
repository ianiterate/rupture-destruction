// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Real-scale box-projected UVs (1 UV unit = 1 m) in the building's own space, so tiling scans line up
    /// across neighbouring pieces, and chunks, sawn halves and cut faces keep the pattern of the piece
    /// they came from. Vertical faces map (along the face, height) so brick courses stay level; level
    /// faces map (x, z). Each material sets its texture's real size with its tiling.
    /// </summary>
    public static class SurfaceUV
    {
        /// <summary>The UV, in metres, of a point with a face normal, both in the building's space.</summary>
        public static Vector2 Project(Vector3 p, Vector3 n)
        {
            Vector3 a = Geometry.Abs(n);
            if (a.y >= a.x && a.y >= a.z) return new Vector2(p.x, p.z);
            if (a.x >= a.z) return new Vector2(p.z * Mathf.Sign(n.x), p.y);
            return new Vector2(-p.x * Mathf.Sign(n.z), p.y);
        }

        /// <summary>Copy of a mesh with UVs projected through a frame (piece space to building space).</summary>
        public static Mesh Reproject(Mesh src, Matrix4x4 frame, string name)
        {
            var m = Object.Instantiate(src);
            m.name = name;
            Apply(m, frame);
            return m;
        }

        /// <summary>Project UVs in place, splitting nothing: meshes here are flat-shaded, one normal per face corner.</summary>
        public static void Apply(Mesh m, Matrix4x4 frame)
        {
            var v = m.vertices;
            var n = m.normals;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
                uv[i] = Project(frame.MultiplyPoint3x4(v[i]), frame.MultiplyVector(n[i]));
            m.uv = uv;
            m.RecalculateTangents();
        }
    }
}
