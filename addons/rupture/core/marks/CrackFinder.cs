// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Finds the lines between the pieces of something that has been cut (see <see cref="CrackMap"/>). The pieces do not say
    /// where they touch, and the sides of a line can be divided differently: two bricks over one. So every edge where the
    /// outside of a piece ends is divided wherever another one meets it, and what two pieces then share is a line. Thread-safe.
    /// </summary>
    sealed class CrackFinder
    {
        const float Finest = 0.0015f;       // m: points nearer to each other than this are one
        const int InStep = 16;              // edges that are matched in one step

        // An edge where the outside of a piece ends, the way its surface faces there.
        readonly struct Rim
        {
            public readonly int piece, from, to;
            public readonly Vector3 normal;

            public Rim(int piece, int from, int to, Vector3 normal)
            {
                this.piece = piece;
                this.from = from;
                this.to = to;
                this.normal = normal;
            }
        }

        // One for each thread, used again and again: found in the middle of a collapse, they would leave much to clear up.
        [System.ThreadStatic] static CrackFinder kept;

        readonly List<Vector3> places = new();
        readonly PointGrid fine = new(), coarse = new();
        readonly List<Rim> rims = new();
        readonly Dictionary<(int, int), (int from, int to, Vector3 normal, int count)> edges = new();
        readonly Dictionary<(int, int), CrackMap.Seam> shared = new();
        readonly List<(float far, int place)> on = new();
        readonly HashSet<int> ends = new();
        float near;

        void Begin(float within, float size)
        {
            near = within;
            fine.Begin(near * 4f);
            coarse.Begin(Mathf.Max(near * 8f, size / 24f));
            places.Clear();
            rims.Clear();
            shared.Clear();
            ends.Clear();
        }

        /// <summary>Finds them.</summary>
        /// <param name="pieces">Per piece the points it is made of and the triangles of its outside.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="gap">How far the pieces lie apart, m.</param>
        /// <returns>The map, with no lines when it has only one piece or none touch.</returns>
        internal static CrackMap Of(IReadOnlyList<(Vector3[] points, int[] triangles)> pieces, Vector3 scale, float gap)
        {
            CrackMap map = null;
            foreach (var found in (kept ??= new CrackFinder()).Search(pieces, scale, gap)) map = found;
            return map;
        }

        /// <summary>The same search in many small steps, for where there is no other thread to do it: a wall of brick takes longer than a frame has.</summary>
        /// <param name="pieces">Per piece the points it is made of and the triangles of its outside.</param>
        /// <param name="scale">How large it is drawn.</param>
        /// <param name="gap">How far the pieces lie apart, m.</param>
        /// <returns>Null after each step but the last, which gives the map, its lines sorted by piece.</returns>
        internal static IEnumerable<CrackMap> InSteps(IReadOnlyList<(Vector3[] points, int[] triangles)> pieces, Vector3 scale, float gap)
        {
            // (With a finder of its own: others are looked for in between.)
            CrackMap map = null;
            foreach (var found in new CrackFinder().Search(pieces, scale, gap)) { yield return null; map = found; }
            map.SortByPiece();
            yield return map;
        }

        IEnumerable<CrackMap> Search(IReadOnlyList<(Vector3[] points, int[] triangles)> pieces, Vector3 scale, float gap)
        {
            Bounds round = default;
            bool any = false;
            foreach (var (points, triangles) in pieces)
                foreach (int i in triangles)
                {
                    Vector3 p = Vector3.Scale(points[i], scale);
                    if (any) round.Encapsulate(p);
                    else round = new Bounds(p, Vector3.zero);
                    any = true;
                }

            Begin(Finest + gap, round.size.magnitude);
            for (int k = 0; k < pieces.Count; k++)
            {
                AddRims(k, pieces[k].points, pieces[k].triangles, scale);
                yield return null;
            }

            foreach (var rim in rims)
            {
                if (ends.Add(rim.from)) coarse.Add(places[rim.from], rim.from);
                if (ends.Add(rim.to)) coarse.Add(places[rim.to], rim.to);
            }

            for (int i = 0; i < rims.Count; i++)
            {
                if (i % InStep == 0) yield return null;
                Match(rims[i]);
            }

            yield return null;
            yield return ToMap(round.size);
        }

        /// <summary>
        /// Finds lines of their own for something that breaks into so few pieces that a crack would have nowhere to run: it is cut
        /// a second time, finer, only to see where the cuts meet the surface.
        /// </summary>
        /// <param name="whole">It, uncut.</param>
        /// <param name="bounds">The box round it.</param>
        /// <param name="settings">How it is cut for this.</param>
        /// <param name="oneSide">Whether only the lines on one of its two faces are wanted: a pane shows them through.</param>
        /// <returns>The map, between the cells it was cut into for this, and where those are. See <see cref="Between"/>.</returns>
        internal static (CrackMap map, Vector3[] cells) Finer(MeshSlicer.Part whole, Bounds bounds, FractureSettings settings, bool oneSide)
        {
            var cells = Fracture.Run(whole, bounds, settings);
            var outsides = new List<(Vector3[], int[])>(cells.Count);
            var middles = new Vector3[cells.Count];
            foreach (var cell in cells)
            {
                var corners = cell.Outside.ToArray();
                var triangles = new int[corners.Length];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
                middles[outsides.Count] = Fracture.BoundsOf(cell).center;
                outsides.Add((corners, triangles));
            }

            var map = Of(outsides, Vector3.one, 0f);
            return (oneSide ? OneSide(map, Geometry.Thinnest(bounds.size)) : map, middles);
        }

        /// <summary>The same lines, told by the pieces that something does break into.</summary>
        /// <param name="finer">What <see cref="Finer"/> found, for something of the same shape and size.</param>
        /// <param name="pieces">The boxes round its pieces.</param>
        internal static CrackMap Between((CrackMap map, Vector3[] cells) finer, Bounds[] pieces)
        {
            var of = System.Array.ConvertAll(finer.cells, middle => NearestTo(middle, pieces));
            var map = finer.map;
            var seams = (CrackMap.Seam[])map.seams.Clone();
            for (int s = 0; s < seams.Length; s++) { seams[s].one = of[seams[s].one]; seams[s].other = of[seams[s].other]; }
            return new CrackMap { at = map.at, seams = seams, first = map.first, meeting = map.meeting, longest = map.longest, thinnest = map.thinnest };
        }

        static int NearestTo(Vector3 point, Bounds[] pieces)
        {
            int nearest = 0;
            float best = float.PositiveInfinity;
            for (int k = 0; k < pieces.Length; k++)
            {
                float far = Geometry.AwayFrom(pieces[k], point);
                if (far >= best) continue;
                best = far;
                nearest = k;
            }

            return nearest;
        }

        static CrackMap OneSide(CrackMap map, int thin)
        {
            var onIt = new List<CrackMap.Seam>();
            foreach (var seam in map.seams) if (seam.normal[thin] > 0.5f) onIt.Add(seam);
            return Join(new CrackMap { at = map.at, seams = onIt.ToArray(), longest = map.longest, thinnest = map.thinnest });
        }

        int PlaceOf(Vector3 p)
        {
            int found = fine.Nearest(p, near, places);
            if (found >= 0) return found;
            places.Add(p);
            fine.Add(p, places.Count - 1);
            return places.Count - 1;
        }

        // The edges of a piece's outside that only one of its triangles has.
        void AddRims(int piece, Vector3[] points, int[] triangles, Vector3 scale)
        {
            edges.Clear();
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Vector3 a = Vector3.Scale(points[triangles[t]], scale), b = Vector3.Scale(points[triangles[t + 1]], scale), c = Vector3.Scale(points[triangles[t + 2]], scale);
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int x = PlaceOf(a), y = PlaceOf(b), z = PlaceOf(c);
                if (x == y || y == z || z == x) continue;
                Count(x, y, normal); Count(y, z, normal); Count(z, x, normal);
            }

            foreach (var edge in edges.Values) if (edge.count == 1) rims.Add(new Rim(piece, edge.from, edge.to, edge.normal));

            void Count(int from, int to, Vector3 normal)
            {
                var key = from < to ? (from, to) : (to, from);
                edges[key] = edges.TryGetValue(key, out var had) ? (had.from, had.to, had.normal, had.count + 1) : (from, to, normal, 1);
            }
        }

        void Match(in Rim rim)
        {
            coarse.Along(places[rim.from], places[rim.to], near, places, on);
            int last = rim.from;
            foreach (var (_, place) in on)
            {
                if (place == rim.from || place == rim.to || place == last) continue;
                Share(rim, last, place);
                last = place;
            }

            Share(rim, last, rim.to);
        }

        // (One that a piece has twice is no end of its outside at all, only a place where its triangles do not meet corner to corner.)
        void Share(in Rim rim, int from, int to)
        {
            var key = from < to ? (from, to) : (to, from);
            if (!shared.TryGetValue(key, out var seam)) seam = new CrackMap.Seam { one = rim.piece, other = -1, from = key.Item1, to = key.Item2, normal = rim.normal };
            else if (seam.other >= 0) return;
            else if (seam.one == rim.piece) seam.other = rim.piece;
            else
            {
                seam.other = rim.piece;
                seam.normal = (seam.normal + rim.normal).normalized;
            }

            shared[key] = seam;
        }

        CrackMap ToMap(Vector3 size)
        {
            var seams = new List<CrackMap.Seam>();
            var at = new List<Vector3>();
            var numbers = new Dictionary<int, int>();
            foreach (var found in shared.Values)
            {
                if (found.other < 0 || found.other == found.one || found.normal == Vector3.zero) continue;
                var seam = found;
                seam.from = Number(found.from);
                seam.to = Number(found.to);
                seams.Add(seam);
            }

            return Join(new CrackMap { at = at.ToArray(), seams = seams.ToArray(), longest = Geometry.Longest(size), thinnest = Geometry.Thinnest(size) });

            int Number(int place)
            {
                if (numbers.TryGetValue(place, out int number)) return number;
                numbers[place] = number = at.Count;
                at.Add(places[place]);
                return number;
            }
        }

        // Which lines meet at each place.
        static CrackMap Join(CrackMap map)
        {
            var seams = map.seams;
            map.first = new int[map.at.Length + 1];
            map.meeting = new int[seams.Length * 2];
            foreach (var seam in seams) { map.first[seam.from + 1]++; map.first[seam.to + 1]++; }
            for (int i = 0; i < map.at.Length; i++) map.first[i + 1] += map.first[i];
            var next = (int[])map.first.Clone();
            for (int s = 0; s < seams.Length; s++) { map.meeting[next[seams[s].from]++] = s; map.meeting[next[seams[s].to]++] = s; }
            return map;
        }
    }
}
