// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Where something that is still whole can crack: the lines on its surface between the pieces it will break into. So a crack
    /// shows where the part will come apart, and each material cracks its own way: concrete in a web, brick along its mortar,
    /// timber along the grain.
    /// </summary>
    sealed class CrackMap
    {
        const float Edge = 0.5f;        // a surface that looks along the shortest side by less than this belongs to both faces

        /// <summary>A line between two pieces, from one place where lines meet to the next.</summary>
        internal struct Seam
        {
            /// <summary>Its two pieces. (Twice the same: it runs over one.)</summary>
            public int one, other;

            /// <summary>The places it runs between.</summary>
            public int from, to;

            /// <summary>The way the surface faces there.</summary>
            public Vector3 normal;
        }

        /// <summary>Where lines meet, at the size the thing has.</summary>
        internal Vector3[] at;

        /// <summary>The lines.</summary>
        internal Seam[] seams;

        /// <summary>The lines at a place are those from <c>first[place]</c> up to <c>first[place + 1]</c> in <see cref="meeting"/>.</summary>
        internal int[] first, meeting;

        /// <summary>Which way its longest side runs, and its shortest: 0 along x, 1 along y, 2 along z.</summary>
        internal int longest, thinnest;

        /// <summary>Adds all the places round a piece, for cracks that run on from the hole it leaves.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="share">How wide they begin, 0 to 1.</param>
        /// <param name="into">Where they are added.</param>
        internal void AddRound(int piece, float share, List<(int place, float share)> into)
        {
            foreach (var seam in seams)
            {
                if (seam.one != piece && seam.other != piece) continue;
                into.Add((seam.from, share));
                into.Add((seam.to, share));
            }
        }

        /// <summary>
        /// Adds the places on a piece that are nearest to a point, for cracks that begin there: one on each of its two faces, as a
        /// crack goes right through.
        /// </summary>
        /// <param name="piece">The piece.</param>
        /// <param name="point">The point.</param>
        /// <param name="share">How wide they begin, 0 to 1.</param>
        /// <param name="into">Where they are added. (Nothing is, if no line runs along the piece.)</param>
        internal void AddNearest(int piece, Vector3 point, float share, List<(int place, float share)> into)
        {
            int front = -1, back = -1;
            float toFront = float.PositiveInfinity, toBack = float.PositiveInfinity;
            foreach (var seam in seams)
            {
                if (seam.one != piece && seam.other != piece) continue;
                float side = seam.normal[thinnest];
                if (side >= -Edge) { Look(seam.from, ref front, ref toFront); Look(seam.to, ref front, ref toFront); }
                if (side <= Edge) { Look(seam.from, ref back, ref toBack); Look(seam.to, ref back, ref toBack); }
            }

            if (front >= 0) into.Add((front, share));
            if (back >= 0 && back != front) into.Add((back, share));

            void Look(int place, ref int nearest, ref float best)
            {
                float far = (at[place] - point).sqrMagnitude;
                if (far >= best) return;
                best = far;
                nearest = place;
            }
        }
    }
}
