// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>How the texture lies on the broken faces of a <see cref="BreakableObject"/>'s pieces, and how those faces are shaded.</summary>
    readonly struct InsideLook
    {
        const float SameCorner = 1e4f;        // corners less than a tenth of a millimetre apart are one

        readonly float scale;
        readonly Rect? region;
        readonly bool smooth;

        /// <summary>Initializes a new instance of the <see cref="InsideLook"/> struct.</summary>
        /// <param name="scale">How large the texture is drawn: 1 one to a metre, 2 twice as fine.</param>
        /// <param name="region">The part of the texture it is drawn from, in UV. Null: all of it.</param>
        /// <param name="smooth">Whether the faces are shaded smooth across their edges.</param>
        internal InsideLook(float scale, Rect? region, bool smooth)
        {
            this.scale = scale;
            this.region = region;
            this.smooth = smooth;
        }

        /// <summary>Gives a piece's broken faces this look. Runs on any thread.</summary>
        /// <param name="piece">The piece's mesh arrays, as they were cut.</param>
        internal void Give(MeshSlicer.Part.Arrays piece)
        {
            if (piece.inner.Length == 0) return;
            if (smooth) Smooth(piece);
            if (!Mathf.Approximately(scale, 1f) || region.HasValue) foreach (int i in piece.inner) piece.uvs[i] *= scale;
            if (region.HasValue) Fit(piece, region.Value);
        }

        // The broken faces fitted into a part of the texture, keeping their proportions.
        static void Fit(MeshSlicer.Part.Arrays piece, Rect region)
        {
            Vector2 lo = Vector2.one * float.MaxValue, hi = Vector2.one * float.MinValue;
            foreach (int i in piece.inner)
            {
                lo = Vector2.Min(lo, piece.uvs[i]);
                hi = Vector2.Max(hi, piece.uvs[i]);
            }

            float span = Mathf.Max(1e-6f, Mathf.Max(hi.x - lo.x, hi.y - lo.y));
            foreach (int i in piece.inner) piece.uvs[i] = region.position + Vector2.Scale((piece.uvs[i] - lo) / span, region.size);
        }

        // One normal for each corner the broken faces share, the faces' own normals added up by their area.
        static void Smooth(MeshSlicer.Part.Arrays piece)
        {
            static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * SameCorner);
            var sum = new Dictionary<Vector3Int, Vector3>();
            for (int t = 0; t + 2 < piece.inner.Length; t += 3)
            {
                int i0 = piece.inner[t], i1 = piece.inner[t + 1], i2 = piece.inner[t + 2];
                Vector3 n = Vector3.Cross(piece.vertices[i1] - piece.vertices[i0], piece.vertices[i2] - piece.vertices[i0]);
                foreach (int i in new[] { i0, i1, i2 })
                {
                    var key = Key(piece.vertices[i]);
                    sum[key] = sum.TryGetValue(key, out var others) ? others + n : n;
                }
            }

            foreach (int i in piece.inner) piece.normals[i] = sum[Key(piece.vertices[i])].normalized;
        }
    }
}
