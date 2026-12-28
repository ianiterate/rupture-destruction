// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    public static partial class MeshSlicer
    {
        // The widest gap in an outline that is bridged, and in a surface that is no hole (m). A sliver too thin to keep leaves one when it is dropped.
        const float Gap = 5e-4f;

        // Segments in any order, chained into the closed outlines they make up.
        sealed class Outlines
        {
            const int MostSteps = 100000;

            readonly List<(Vector3 from, Vector3 to)> segments = new();
            readonly Dictionary<Vector3Int, List<int>> endsAt = new();   // the segments that begin or end at a place
            readonly Weld weld = new();
            readonly bool[] used;
            readonly bool close;

            /// <summary>The outlines, without corners that lie on a straight line.</summary>
            internal List<List<Vector3>> Loops { get; } = new();

            /// <summary>Whether every segment ended up in a closed outline: none was dropped and no gap bridged.</summary>
            internal bool Whole { get; private set; } = true;

            /// <summary>The area of what did not close, m2.</summary>
            internal float Lost { get; private set; }

            /// <summary>Initializes a new instance of the <see cref="Outlines"/> class from loose segments, and joins them.</summary>
            /// <param name="segments">What a plane cuts of a surface, or the rims of its holes.</param>
            /// <param name="close">An outline with a stretch missing, where the mesh has a hole, is closed with a straight line.</param>
            internal Outlines(List<(Vector3, Vector3)> segments, bool close = false)
            {
                this.close = close;
                foreach (var (from, to) in segments)
                {
                    Vector3Int first = weld.Of(from), last = weld.Of(to);
                    if (first == last) { Whole = false; continue; }
                    AddEnd(first);
                    AddEnd(last);
                    this.segments.Add((from, to));
                }

                used = new bool[this.segments.Count];
                for (int i = 0; i < used.Length; i++) if (!used[i]) AddFrom(i);
            }

            void AddEnd(Vector3Int place)
            {
                if (!endsAt.TryGetValue(place, out var ends)) endsAt[place] = ends = new List<int>();
                ends.Add(segments.Count);
            }

            void AddFrom(int first)
            {
                var chain = new List<Vector3>();
                if (Follow(first, chain)) { Loops.Add(Simplify(chain)); return; }
                Whole = false;
                if (close && Encloses(chain)) Loops.Add(Simplify(chain));
                else Lost += Enclosed(chain);
            }

            // From segment to segment, until the chain is back where it began. False: it does not get there.
            bool Follow(int first, List<Vector3> chain)
            {
                used[first] = true;
                chain.Add(segments[first].from);
                Vector3 end = segments[first].to;
                var home = weld.Of(chain[0]);
                bool turned = false;
                int steps = 0;
                while (weld.Of(end) != home)
                {
                    if (steps++ == MostSteps) return false;
                    chain.Add(end);
                    int next = UnusedAt(end);
                    // An open chain goes on across the gap...
                    if (next < 0 && OverGap(chain, ref end, out next))
                    {
                        Whole = false;
                        if (next < 0) break;   // (across the gap it began)
                    }

                    // ...or else on from its other end, so that all of the outline is in one chain.
                    if (next < 0)
                    {
                        if (!close || turned) return false;
                        turned = true;
                        chain.Reverse();
                        home = weld.Of(chain[0]);
                        end = chain[^1];
                        chain.RemoveAt(chain.Count - 1);
                        continue;
                    }

                    used[next] = true;
                    end = OtherEnd(segments[next], end);
                }

                return chain.Count >= 3;
            }

            Vector3 OtherEnd((Vector3 from, Vector3 to) segment, Vector3 end) => weld.Of(segment.from) == weld.Of(end) ? segment.to : segment.from;

            int UnusedAt(Vector3 point)
            {
                foreach (int i in endsAt[weld.Of(point)]) if (!used[i]) return i;
                return -1;
            }

            // From the open end of a chain to the nearest loose end within the gap: another segment's (next), or the
            // chain's own start (next is -1). False: there is none.
            bool OverGap(List<Vector3> chain, ref Vector3 end, out int next)
            {
                next = -1;
                Vector3 from = end;
                float nearest = Gap * Gap, home = (chain[0] - from).sqrMagnitude;
                bool found = chain.Count >= 3 && home < nearest;
                if (found) nearest = home;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (used[i]) continue;
                    float first = (segments[i].from - from).sqrMagnitude, last = (segments[i].to - from).sqrMagnitude;
                    if (Mathf.Min(first, last) >= nearest) continue;
                    nearest = Mathf.Min(first, last);
                    end = last < first ? segments[i].to : segments[i].from;
                    next = i;
                    found = true;
                }

                return found;
            }
        }

        // Whether a chain goes round something, and is not just a line.
        static bool Encloses(List<Vector3> chain)
        {
            var across = new Bounds(chain[0], Vector3.zero);
            foreach (var p in chain) across.Encapsulate(p);
            return chain.Count >= 3 && Enclosed(chain) > 1e-2f * across.size.sqrMagnitude;
        }

        // The area a chain of points goes round, closed by a straight line: next to none for a hair that lies in the plane.
        static float Enclosed(List<Vector3> chain)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 1; i + 1 < chain.Count; i++) sum += Vector3.Cross(chain[i] - chain[0], chain[i + 1] - chain[0]);
            return sum.magnitude * 0.5f;
        }
    }
}
