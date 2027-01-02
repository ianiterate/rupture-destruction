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

        // The lines along a piece are those from begins[piece] up to begins[piece + 1] in along, in the order they have in the map.
        int[] begins, along;

        /// <summary>Sorts the lines by their pieces. Done by itself when it is first asked for; a wall of brick has thousands, so do it beside the game where you can.</summary>
        internal void SortByPiece()
        {
            int pieces = 0;
            foreach (var seam in seams) pieces = Mathf.Max(pieces, Mathf.Max(seam.one, seam.other) + 1);
            var starts = new int[pieces + 1];
            foreach (var seam in seams)
            {
                if (seam.one >= 0) starts[seam.one + 1]++;
                if (seam.other >= 0 && seam.other != seam.one) starts[seam.other + 1]++;
            }

            for (int i = 0; i < pieces; i++) starts[i + 1] += starts[i];
            var next = (int[])starts.Clone();
            var sorted = new int[starts[pieces]];
            for (int s = 0; s < seams.Length; s++)
            {
                if (seams[s].one >= 0) sorted[next[seams[s].one]++] = s;
                if (seams[s].other >= 0 && seams[s].other != seams[s].one) sorted[next[seams[s].other]++] = s;
            }

            along = sorted;
            begins = starts;
        }

        System.ReadOnlySpan<int> Along(int piece)
        {
            if (begins == null) SortByPiece();
            return piece < 0 || piece + 1 >= begins.Length ? default : new System.ReadOnlySpan<int>(along, begins[piece], begins[piece + 1] - begins[piece]);
        }

        /// <summary>Adds all the places round a piece, for cracks that run on from the hole it leaves.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="share">How wide they begin, 0 to 1.</param>
        /// <param name="into">Where they are added.</param>
        internal void AddRound(int piece, float share, List<(int place, float share)> into)
        {
            foreach (int s in Along(piece))
            {
                var seam = seams[s];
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
            foreach (int s in Along(piece))
            {
                var seam = seams[s];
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
