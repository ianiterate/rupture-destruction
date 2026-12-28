// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Lets cracks run over a <see cref="CrackMap"/> from where something was hurt: along the weakest lines first, narrower the
    /// farther they get. How far open each line is it keeps for both its ends, from 1 (as wide as it gets) down to nothing; below 0 it is closed.
    /// </summary>
    static class CrackSpread
    {
        const float Closed = -1f;

        // Kept from one time to the next. (Only used in the main thread.)
        static readonly List<(float open, int place)> heap = new();
        static float[] open = System.Array.Empty<float>();
        static int[] by = System.Array.Empty<int>();       // the line along which the crack got there
        static bool[] done = System.Array.Empty<bool>();

        /// <summary>All lines of a map, closed.</summary>
        internal static float[] None(CrackMap map)
        {
            var ends = new float[map.seams.Length * 2];
            System.Array.Fill(ends, Closed);
            return ends;
        }

        /// <summary>Lets cracks run on from some places. What was open farther stays so.</summary>
        /// <param name="map">The lines.</param>
        /// <param name="from">The places, and how wide the cracks begin at each, 0 to 1.</param>
        /// <param name="style">How the material cracks.</param>
        /// <param name="salt">A number of its own, so that two of the same thing do not crack alike.</param>
        /// <param name="ends">How far open both ends of each line are.</param>
        /// <returns>Whether any line is open farther than before.</returns>
        internal static bool Run(CrackMap map, List<(int place, float share)> from, CrackStyle style, uint salt, float[] ends)
        {
            Begin(map.at.Length);
            foreach (var (place, share) in from) Reach(place, share, -1);
            while (heap.Count > 0)
            {
                var (at, place) = Take();
                if (done[place]) continue;
                done[place] = true;
                for (int i = map.first[place]; i < map.first[place + 1]; i++)
                {
                    int s = map.meeting[i];
                    var seam = map.seams[s];
                    float left = at - Cost(map, s, style, salt);
                    if (left > 0f) Reach(seam.from == place ? seam.to : seam.from, left, s);
                }
            }

            return Note(map, style, salt, ends);
        }

        static bool Note(CrackMap map, CrackStyle style, uint salt, float[] ends)
        {
            bool more = false;
            for (int s = 0; s < map.seams.Length; s++)
            {
                var seam = map.seams[s];
                if (!done[seam.from] && !done[seam.to]) continue;
                // (An end it does not get to: it stops on the way there.)
                float cost = Cost(map, s, style, salt);
                float a = done[seam.from] ? open[seam.from] : open[seam.to] - cost, b = done[seam.to] ? open[seam.to] : open[seam.from] - cost;
                bool ring = done[seam.from] && done[seam.to] && by[seam.from] != s && by[seam.to] != s;
                if (ring) { a -= style.ring; b -= style.ring; }
                if (Mathf.Max(a, b) <= 0f) continue;
                more |= a > ends[2 * s] + 1e-3f || b > ends[2 * s + 1] + 1e-3f;
                ends[2 * s] = Mathf.Max(ends[2 * s], a);
                ends[2 * s + 1] = Mathf.Max(ends[2 * s + 1], b);
            }

            return more;
        }

        // What of its width a crack loses along a line.
        static float Cost(CrackMap map, int s, CrackStyle style, uint salt)
        {
            Vector3 way = map.at[map.seams[s].to] - map.at[map.seams[s].from];
            float length = way.magnitude;
            if (style.across > 1f && length > 0f) length *= Mathf.Lerp(style.across, 1f, Mathf.Abs(way[map.longest]) / length);
            return length / style.reach * (1f + style.uneven * Any((uint)s, salt));
        }

        /// <summary>A number from 0 to 1 that is always the same for the same two.</summary>
        internal static float Any(uint one, uint other)
        {
            uint h = (one * 2654435761u) ^ (other * 2246822519u);
            h ^= h >> 15;
            h *= 3266489917u;
            h ^= h >> 13;
            return (h & 0xFFFFFF) / 16777215f;
        }

        static void Begin(int places)
        {
            heap.Clear();
            if (open.Length < places)
            {
                open = new float[places * 2];
                by = new int[places * 2];
                done = new bool[places * 2];
            }

            System.Array.Clear(open, 0, places);
            System.Array.Clear(done, 0, places);
        }

        static void Reach(int place, float how, int along)
        {
            if (done[place] || how <= open[place]) return;
            open[place] = how;
            by[place] = along;
            Put(how, place);
        }

        // The widest first.
        static void Put(float how, int place)
        {
            heap.Add((how, place));
            int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].open < heap[i].open)
            {
                (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
                i = (i - 1) / 2;
            }
        }

        static (float open, int place) Take()
        {
            var top = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int widest = i, left = (2 * i) + 1;
                if (left < last && heap[left].open > heap[widest].open) widest = left;
                if (left + 1 < last && heap[left + 1].open > heap[widest].open) widest = left + 1;
                if (widest == i) return top;
                (heap[i], heap[widest]) = (heap[widest], heap[i]);
                i = widest;
            }
        }
    }
}
