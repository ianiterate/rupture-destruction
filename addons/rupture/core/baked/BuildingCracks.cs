// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// Draws the cracks in a baked building: along the lines between the pieces of an element, from where <see cref="PieceCracks"/>
    /// has it cracked. A line whose two pieces have parted is drawn no more: there the building is broken.
    /// </summary>
    sealed class BuildingCracks : System.IDisposable
    {
        const int MostLines = 12000;        // open lines a building draws: what cracks after that stays as it is
        const int MostAFrame = 3;           // elements that are worked out anew in a frame
        const int Unknown = -1;
        const int MostMeshes = 1;           // meshes that are made anew in a frame only for more cracks in what they are of

        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PieceCracks cracked;

        // An element with cracks in it.
        sealed class Cracked
        {
            public int element;
            public CrackMap map;
            public CrackLines lines;
            public float[] ends;                // how far each line is open, at both ends
            public int with;                    // what the whole element goes with; ElementBroken: see rides
            public int[] rides;                 // per line
            public float born;
            public bool away;                   // all of it lies in rubble that can break again: its lines do not count among the open ones
            public int moves = Unknown;         // how often it had gone elsewhere when it was last looked at (see BuildingPieces.moves)
        }

        readonly Dictionary<int, Cracked> all = new();
        readonly Dictionary<int, MarkMesh> meshes = new();      // by what they go with: a loose part, or a section of what stands
        readonly HashSet<int> stale = new();                    // what is in them has changed place: they cannot wait
        readonly List<int> grown = new();                       // there is more in them: they can
        readonly List<int> gone = new();
        readonly List<(int place, float share)> from = new();
        int open;

        /// <summary>Initializes a new instance of the <see cref="BuildingCracks"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingCracks(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            cracked = building.cracked;
        }

        /// <summary>How many lines are open (for the tests).</summary>
        internal int Open => open;

        /// <summary>How many lines are open in an element, and how many of those are drawn where it is now (for the tests).</summary>
        internal (int open, int drawn) LinesOf(int m)
        {
            if (!all.TryGetValue(m, out var one)) return (0, 0);
            int shown = 0;
            for (int s = 0; s < one.rides.Length; s++) if (one.lines.first[s + 1] > one.lines.first[s] && (one.with != ElementBroken ? one.with : one.rides[s]) != Gone) shown++;
            return (one.lines.Open, shown);
        }

        // The mesh something is in. What stands is in one for each section of the building, so that one more crack does not renew them all.
        static int KeyOf(int ride, int section) => ride == Standing ? -10 - section : ride;

        static int RideOf(int key) => key <= -10 ? Standing : key;

        /// <summary>Every frame: what cracked since is worked out, and every crack is drawn where its pieces are now.</summary>
        internal void Draw(Matrix4x4 root)
        {
            if (!building.showCracks || (cracked.News == 0 && all.Count == 0)) return;
            using var perf = RupturePerf.Measure("Cracks.Draw");
            if (building.replay == null) Spread();
            Follow();
            for (int i = 0; i < MostMeshes && grown.Count > 0; i++) MakeOne(grown[0]);
            if (meshes.Count == 0) return;
            MarkDrawing.FollowLight();
            foreach (var (key, mesh) in meshes)
                if (FrameOf(RideOf(key), root, out var frame)) mesh.Draw(frame, building.layer);
        }

        bool FrameOf(int ride, Matrix4x4 root, out Matrix4x4 frame)
        {
            if (building.replay != null) return building.replay.FrameOf(ride, root, out frame);
            frame = ride == Standing ? root : bodies.all[ride].Frame;
            return true;
        }

        void Spread()
        {
            // (Each gets one turn: what waits for its map waits for the next frame.)
            for (int turns = cracked.News, worked = 0; turns > 0 && worked < MostAFrame; turns--)
            {
                int m = cracked.Next(out var why);
                if (!all.TryGetValue(m, out var one) && open < MostLines && IsThere(m) && !TryMap(m, why, out one))
                {
                    cracked.Later(m);
                    continue;
                }

                if (one != null)
                {
                    worked++;
                    Run(one, why);
                }

                cracked.Done(m);
            }
        }

        // Whether two pieces of it are still together. (In a collapse most of what is struck is gone by the time it would crack.)
        bool IsThere(int m)
        {
            if (pieces.elementState[m] != ElementBroken) return true;
            var (first, end) = structure.PiecesOf(m);
            int stand = 0;
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing) stand++;
            return stand > 1;
        }

        // False: its map is not there yet. Null: it has none.
        bool TryMap(int m, List<PieceCracks.Cause> why, out Cracked one)
        {
            one = null;
            var e = structure.elements[m];
            Vector3 scale = e.toStructure.lossyScale;
            Vector3? struck = why[0].struck ? Vector3.Scale(pieces.toShape[m].MultiplyPoint3x4(why[0].at), scale) : null;
            if (!building.common.cracks.TryGet(e.shape, scale, pieces.MatterOf(m), struck, out var map)) return false;
            if (map == null || map.seams.Length == 0) return true;
            one = new Cracked { element = m, map = map, ends = CrackSpread.None(map), rides = new int[map.seams.Length], with = Gone, born = Time.time };
            System.Array.Fill(one.rides, Gone);
            return true;
        }

        void Run(Cracked one, List<PieceCracks.Cause> why)
        {
            var e = structure.elements[one.element];
            Vector3 scale = e.toStructure.lossyScale;
            from.Clear();
            foreach (var cause in why)
            {
                if (cause.round) one.map.AddRound(cause.piece - e.firstPiece, cause.share, from);
                else one.map.AddNearest(cause.piece - e.firstPiece, Vector3.Scale(pieces.toShape[one.element].MultiplyPoint3x4(cause.at), scale), cause.share, from);
            }

            var style = cracked.StyleOf(one.element);
            uint salt = (uint)one.element + 1;
            if (from.Count == 0 || !CrackSpread.Run(one.map, from, style, salt, one.ends)) return;
            var before = one.lines;
            var to = e.toStructure * Matrix4x4.Scale(new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z));
            one.lines = CrackLines.Of(one.map, one.ends, style, salt, to, to.inverse.MultiplyVector(Vector3.up).normalized, before: before);
            if (!one.away) open += one.lines.Open - (before?.Open ?? 0);
            before?.Dispose();
            all[one.element] = one;
            Grow(one);
        }

        // Every mesh it is in is to be made anew.
        void Grow(Cracked one)
        {
            int section = structure.elements[one.element].section;
            if (one.with != ElementBroken) Grow(KeyOf(one.with, section));
            else foreach (int ride in one.rides) Grow(KeyOf(ride, section));
        }

        void Grow(int key)
        {
            if (key != Gone && !grown.Contains(key)) grown.Add(key);
        }

        // Finds what has come loose, broken or gone since, and makes the meshes of those cracks anew.
        void Follow()
        {
            foreach (var one in all.Values) Follow(one);
            foreach (int m in gone)
            {
                if (!all[m].away) open -= all[m].lines.Open;
                all[m].lines.Dispose();
                all.Remove(m);
            }

            gone.Clear();
            stale.Remove(Gone);
            if (stale.Count == 0) return;
            FindStretches();
            foreach (int key in stale) Make(key);
            stale.Clear();
        }

        void Follow(Cracked one)
        {
            // (Most have not moved since the last frame, and a floor can have a thousand lines.)
            int moves = building.replay == null ? pieces.moves[one.element] : Unknown;
            if (moves != Unknown && one.moves == moves) return;
            one.moves = moves;
            int m = one.element, first = structure.elements[m].firstPiece, section = structure.elements[m].section, with = WithOf(one);
            bool isNew = one.with == Gone && building.replay == null;       // it was in no mesh yet: nothing is wrong for as long as it waits
            if (with != one.with)
            {
                if (one.with != ElementBroken) stale.Add(KeyOf(one.with, section));
                // (Its lines went with it until now.)
                if (with == ElementBroken) System.Array.Fill(one.rides, one.with);
                else if (one.with == ElementBroken) foreach (int ride in one.rides) stale.Add(KeyOf(ride, section));
                one.with = with;
                if (with != ElementBroken) Add(KeyOf(with, section));
            }

            bool any = with != Gone;
            if (with == ElementBroken)
            {
                any = false;
                for (int s = 0; s < one.rides.Length; s++)
                {
                    int now = StateOf(m, first + one.map.seams[s].one);
                    if (now != Gone && now != StateOf(m, first + one.map.seams[s].other)) now = Gone;
                    any |= now != Gone;
                    if (now == one.rides[s]) continue;
                    stale.Add(KeyOf(one.rides[s], section));
                    Add(KeyOf(now, section));
                    one.rides[s] = now;
                }
            }

            if (building.replay != null) return;
            bool away = !any && pieces.SomeMayComeBack(m);
            if (away != one.away) open += away ? -one.lines.Open : one.lines.Open;
            one.away = away;
            // (What is on a recording can be seen again.)
            if (any || away) return;
            if (building.tapes == 0) gone.Add(m);
            else one.moves = Unknown;

            void Add(int key)
            {
                if (isNew) Grow(key);
                else stale.Add(key);
            }
        }

        // Lines that follow each other in an element and are in the same mesh.
        readonly struct Stretch
        {
            internal readonly Cracked one;
            internal readonly int from, end;

            internal Stretch(Cracked one, int from, int end)
            {
                this.one = one;
                this.from = from;
                this.end = end;
            }
        }

        // What goes into each of the meshes that are made anew, found in one go: in a collapse there are dozens in a frame.
        readonly Dictionary<int, List<Stretch>> stretches = new();
        readonly Stack<List<Stretch>> spareStretches = new();

        void FindStretches()
        {
            foreach (var one in all.Values)
            {
                int section = structure.elements[one.element].section, lines = one.rides.Length;
                if (one.with != ElementBroken)
                {
                    AddStretch(KeyOf(one.with, section), new Stretch(one, 0, lines));
                    continue;
                }

                for (int s = 0, end; s < lines; s = end)
                {
                    for (end = s + 1; end < lines && one.rides[end] == one.rides[s];) end++;
                    AddStretch(KeyOf(one.rides[s], section), new Stretch(one, s, end));
                }
            }
        }

        void AddStretch(int key, Stretch stretch)
        {
            if (!stale.Contains(key)) return;
            if (!stretches.TryGetValue(key, out var those)) stretches[key] = those = spareStretches.Count > 0 ? spareStretches.Pop() : new List<Stretch>();
            those.Add(stretch);
        }

        int WithOf(Cracked one)
        {
            if (building.replay == null) return pieces.elementState[one.element];
            if (!building.replay.Shows(one.born)) return Gone;
            return building.replay.InPieces(one.element) ? ElementBroken : building.replay.RideOf(one.element, 0);
        }

        int StateOf(int m, int g) => building.replay != null ? building.replay.RideOf(m, g) : pieces.state[g];

        void MakeOne(int key)
        {
            stale.Add(key);
            FindStretches();
            stale.Clear();
            Make(key);
        }

        void Make(int key)
        {
            grown.Remove(key);
            MarkMesh.Begin();
            if (stretches.Remove(key, out var those))
            {
                foreach (var part in those) MarkMesh.Add(part.one.lines, part.from, part.end);
                those.Clear();
                spareStretches.Push(those);
            }

            bool had = meshes.TryGetValue(key, out var mesh);
            if (MarkMesh.Nothing)
            {
                if (had) mesh.Dispose();
                meshes.Remove(key);
                return;
            }

            if (!had) meshes[key] = mesh = new MarkMesh();
            mesh.End();
        }

        /// <summary>What lies still for good becomes part of the rubble, with the cracks in it.</summary>
        /// <param name="body">The part that is merged.</param>
        /// <param name="batch">What it is merged into.</param>
        /// <param name="frame">Where it lies.</param>
        internal void Hand(BakedBody body, RubbleField.Batch batch, Matrix4x4 frame)
        {
            if (all.Count == 0) return;
            Follow();
            if (grown.Contains(body.id)) MakeOne(body.id);
            if (meshes.TryGetValue(body.id, out var mesh)) mesh.Hand(batch, frame);
        }

        /// <summary>None of them are left: the building is put back whole.</summary>
        internal void Forget() => Dispose();

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var mesh in meshes.Values) mesh.Dispose();
            meshes.Clear();
            foreach (var one in all.Values) one.lines.Dispose();
            all.Clear();
            stale.Clear();
            grown.Clear();
            open = 0;
        }
    }
}
