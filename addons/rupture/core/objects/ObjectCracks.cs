// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The cracks in an object that a blow or a bullet hurt and did not break: along the lines between the pieces it was cut into,
    /// so they show where it will come apart. One that holds together has them round what was struck out of it as well. They are a
    /// look and no more.
    /// </summary>
    sealed class ObjectCracks : System.IDisposable
    {
        const float Least = 0.05f;          // of what breaks it: a weaker blow leaves nothing to see
        const float FromBlows = 0.6f;       // how cracked it is by a blow that all but breaks it
        const float More = 0.04f;           // less than this more at the same place is not worth drawing anew
        const int Whole = -1, Loose = -2;   // what a line goes with, if not with a group of pieces

        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly ObjectSources sources;
        readonly ObjectCutting cutting;
        readonly HeldPieces held;

        // Something that lets cracks run, in the space the pieces are cut in.
        struct Cause
        {
            public int piece;       // -1: whichever is nearest
            public Vector3 at;
            public float share;
            public bool adds;       // to what that piece has already
            public bool round;      // from all round the piece, which is gone
        }

        readonly List<Cause> causes = new();
        readonly List<(int place, float share)> from = new();
        readonly Dictionary<int, MarkMesh> meshes = new();      // by what they go with
        readonly HashSet<int> stale = new();
        readonly Dictionary<int, List<int>> open = new();       // the open lines of the groups that changed
        List<MeshSlicer.Part.Arrays> cut;       // the pieces the map is of
        List<(Vector3[] points, int[] triangles)> outsides;     // those that were read so far
        Task<CrackMap> finding;
        IEnumerator<CrackMap> searching;        // the same without another thread: a little in each frame
        CrackMap map;
        CrackLines lines;
        float[] ends, of;                       // how far each line is open, at both ends; how cracked each piece is
        (CrackStyle style, uint salt, Vector3 up, float lift) madeWith;     // the lines
        int[] with;                             // per line: the group of pieces it goes with
        (Vector3 at, float share) last;         // of the blow before: a field strikes the same place again and again

        /// <summary>Initializes a new instance of the <see cref="ObjectCracks"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectCracks(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            sources = target.Sources;
            cutting = target.Cutting;
            held = target.Held;
        }

        /// <summary>How many lines are open (for the tests).</summary>
        internal int Open => lines == null ? 0 : lines.Open;

        /// <summary>How many pieces' shapes it has read so far (for the tests).</summary>
        internal int Read => cut == null ? 0 : outsides?.Count ?? cut.Count;

        // Null: it does not crack. (What bends or moves with bones leaves the lines behind, and what is cut at the blow has none yet.)
        CrackStyle Style
        {
            get
            {
                bool lies = !solid.skinned && !(target.meltable && target.meltable.Melted > 0f);
                return target.showCracks && lies && (cutting.arrays != null || cutting.CutsAhead) ? CrackStyle.Of(target.Material.behaviour) : null;
            }
        }

        /// <summary>A blow landed that did not break it.</summary>
        /// <param name="point">Where, in the world.</param>
        /// <param name="energy">Its energy, with what earlier ones left, J.</param>
        /// <param name="breaks">The energy that would have broken it, J.</param>
        internal void Struck(Vector3 point, float energy, float breaks)
        {
            if (energy < breaks * Least) return;
            float share = FromBlows * Mathf.Sqrt(Mathf.Clamp01(energy / Mathf.Max(breaks, 1e-6f)));
            if (share < last.share + More && share >= last.share && (point - last.at).sqrMagnitude < 1e-4f) return;
            last = (point, share);
            Add(point, share, false);
        }

        /// <summary>A bullet marked it. Each one adds to the last.</summary>
        /// <param name="point">Where, in the world.</param>
        /// <param name="calibre">How thick the bullet is, m.</param>
        internal void Shot(Vector3 point, float calibre)
        {
            var style = Style;
            if (style != null) Add(point, style.Shot(calibre), true);
        }

        /// <summary>A piece was struck out of what holds together: what is left round the hole is cracked.</summary>
        /// <param name="piece">The piece.</param>
        internal void Lost(int piece)
        {
            var style = Style;
            if (style != null) causes.Add(new Cause { piece = piece, share = style.besideHole, round = true });
        }

        void Add(Vector3 point, float share, bool adds)
        {
            if (Style == null || (target.IsBroken && held.objects == null)) return;
            var cause = new Cause { piece = -1, share = share, adds = adds, at = solid.Frame().inverse.MultiplyPoint3x4(point) };
            if (held.objects != null)
            {
                cause.piece = held.NearestTo(point);
                if (cause.piece < 0) return;
                cause.at = held.PlaceOf(cause.piece).inverse.MultiplyPoint3x4(point);
            }

            causes.Add(cause);
        }

        float AwayFrom(int piece, Vector3 at) => Geometry.AwayFrom(cutting.meshes[piece].bounds, at);

        /// <summary>Every frame: works out what cracked since, and draws it.</summary>
        internal void Draw()
        {
            if (causes.Count == 0 && lines == null) return;
            // (Broken to bits, or cut anew: these are not its lines any more.)
            if ((target.IsBroken && held.objects == null) || (cut != null && cut != cutting.arrays)) { Forget(); return; }
            using var perf = RupturePerf.Measure("Cracks.Draw");
            bool runs = causes.Count > 0 && Find() && HasTime();
            if (runs) { drawing.Start(); Run(); }
            if (lines != null && !held.onBones) Follow();
            if (runs) drawing.Stop();
            if (lines == null || held.onBones) return;
            MarkDrawing.FollowLight();
            foreach (var (group, mesh) in meshes)
                if (PlaceOf(group, out var place)) mesh.Draw(place, target.gameObject.layer);
        }

        bool PlaceOf(int group, out Matrix4x4 place)
        {
            place = solid.Frame();
            if (group == Whole) return sources.shown && sources.shown.enabled && !sources.shown.forceRenderingOff;
            for (int i = 0; i < held.objects.Length; i++)
            {
                if (held.groupOf[i] != group || !held.objects[i]) continue;
                place = held.PlaceOf(i);
                return held.objects[i].activeInHierarchy;
            }

            return false;
        }

        // Whether the lines are known. They are looked for when it first cracks, beside the game.
        bool Find()
        {
            if (map != null) return true;
            if (cutting.arrays == null) return false;
            if (searching != null) return SearchOn();
            if (finding == null)
            {
                cut = cutting.arrays;
                outsides ??= new List<(Vector3[] points, int[] triangles)>(cut.Count);
                if (!ReadSome()) return false;
                var read = outsides;
                float gap = target.crackWidth;
                if (InSteps)
                {
                    searching = CrackFinder.InSteps(read, Vector3.one, gap).GetEnumerator();
                    outsides = null;
                    return false;
                }

                finding = Work.Run(() =>
                {
                    var found = CrackFinder.Of(read, Vector3.one, gap);
                    found.SortByPiece();
                    return found;
                });
                outsides = null;
            }

            if (!finding.IsCompleted) return false;
            if (finding.Status != TaskStatus.RanToCompletion) Debug.LogException(finding.Exception, target);
            var result = finding.Status == TaskStatus.RanToCompletion ? finding.Result : new CrackMap { at = System.Array.Empty<Vector3>(), seams = System.Array.Empty<CrackMap.Seam>(), first = new int[1], meeting = System.Array.Empty<int>() };
            finding = null;
            return Found(result);
        }

        /// <summary>Whether the lines are looked for a little in each frame: where there is no other thread, as in a browser. (A test can ask for it.)</summary>
        internal static bool InSteps { get; set; } = !Work.Threaded;

        const double SearchingInFrame = 3.0;    // ms, over all objects
        static readonly System.Diagnostics.Stopwatch search = new();
        static int searchedIn = -1;

        bool SearchOn()
        {
            if (searchedIn != Time.frameCount) { searchedIn = Time.frameCount; search.Reset(); }
            CrackMap found = null;
            search.Start();
            while (found == null && search.Elapsed.TotalMilliseconds < SearchingInFrame && searching.MoveNext()) found = searching.Current;
            search.Stop();
            if (found == null) return false;
            searching = null;
            return Found(found);
        }

        bool Found(CrackMap its)
        {
            map = its;
            ends = CrackSpread.None(map);
            of = new float[cut.Count];
            with = new int[map.seams.Length];
            System.Array.Fill(with, Loose);
            return true;
        }

        // Several walls struck by one blow all want their cracks in the same frame: those for which there is no time have them in the next.
        const double DrawingInFrame = 2.0;      // ms, over all objects
        static readonly System.Diagnostics.Stopwatch drawing = new();
        static int drawnIn = -1;

        static bool HasTime()
        {
            if (drawnIn != Time.frameCount) { drawnIn = Time.frameCount; drawing.Reset(); }
            return drawing.Elapsed.TotalMilliseconds < DrawingInFrame;
        }

        const double ReadingInFrame = 1.0;      // ms, over all objects
        static readonly System.Diagnostics.Stopwatch reading = new();
        const int MostReadInFrame = 300;        // pieces, over all objects
        static int frame = -1, readNow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => frame = drawnIn = searchedIn = -1;

        // The pieces' shapes, back from their meshes. A few in each frame: this begins in the frame of a blow, which has enough to do. True: all are read.
        bool ReadSome()
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; reading.Reset(); readNow = 0; }
            reading.Start();
            while (outsides.Count < cut.Count && readNow < MostReadInFrame && reading.Elapsed.TotalMilliseconds < ReadingInFrame) { outsides.Add(OutsideOf(outsides.Count)); readNow++; }
            reading.Stop();
            return outsides.Count == cut.Count;
        }

        // A piece's corners, and the triangles of its outside without the decoration on it.
        (Vector3[] points, int[] triangles) OutsideOf(int piece)
        {
            var arrays = cut[piece];
            var mesh = cutting.meshes[piece];
            var outside = new List<int>();
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                if (arrays.IsInside(sub)) continue;
                foreach (int i in mesh.GetTriangles(sub)) if (arrays.bare == 0 || i < arrays.bare) outside.Add(i);
            }

            return (mesh.vertices, outside.ToArray());
        }

        void Run()
        {
            from.Clear();
            foreach (var cause in causes)
            {
                int piece = cause.piece;
                if (piece < 0)
                    for (int i = 0; i < cut.Count; i++) if (piece < 0 || AwayFrom(i, cause.at) < AwayFrom(piece, cause.at)) piece = i;
                if (piece < 0) continue;
                of[piece] = Mathf.Min(1f, cause.adds ? of[piece] + cause.share : Mathf.Max(of[piece], cause.share));
                if (cause.round) map.AddRound(piece, cause.share, from);
                else map.AddNearest(piece, cause.at, of[piece], from);
            }

            causes.Clear();
            var style = Style;
            uint salt = (uint)target.start.position.GetHashCode() + (uint)target.seed;
            if (style == null || from.Count == 0 || !CrackSpread.Run(map, from, style, salt, ends)) return;
            // (Up is where it was when it started, for a wall that has been knocked over.)
            Vector3 up = Quaternion.Inverse(target.transform.parent ? target.transform.parent.rotation * target.start.rotation : target.start.rotation) * Vector3.up;
            // (What has not opened since is as it was, unless it is made of something else now.)
            var made = (style, salt, up, target.crackWidth);
            var before = lines;
            lines = CrackLines.Of(map, ends, style, salt, Matrix4x4.identity, up, target.crackWidth, made.Equals(madeWith) ? before : null);
            madeWith = made;
            before?.Dispose();
            foreach (int group in with) stale.Add(group);
        }

        // Which group each line goes with now, and the meshes of those where that changed.
        void Follow()
        {
            for (int s = 0; s < with.Length; s++)
            {
                int now = Whole;
                if (held.objects != null)
                {
                    int one = held.groupOf[map.seams[s].one], other = held.groupOf[map.seams[s].other];
                    now = one >= 0 && one == other ? one : Loose;
                }

                if (now == with[s]) continue;
                stale.Add(with[s]);
                stale.Add(now);
                with[s] = now;
            }

            stale.Remove(Loose);
            if (stale.Count == 0) return;
            // (The open lines of each group, sorted in one go: a wall that comes down falls into dozens of groups.)
            foreach (var its in open.Values) its.Clear();
            for (int s = 0; s < with.Length; s++)
            {
                if (lines.first[s] == lines.first[s + 1] || !stale.Contains(with[s])) continue;
                if (!open.TryGetValue(with[s], out var its)) open[with[s]] = its = new List<int>();
                its.Add(s);
            }

            foreach (int group in stale) Make(group);
            stale.Clear();
        }

        void Make(int group)
        {
            // (Most of what falls has none.)
            bool any = open.TryGetValue(group, out var its) && its.Count > 0;
            if (!any && !meshes.ContainsKey(group)) return;
            MarkMesh.Begin();
            if (any) foreach (int s in its) MarkMesh.Add(lines, s, s + 1);
            if (!meshes.TryGetValue(group, out var mesh)) meshes[group] = mesh = new MarkMesh();
            mesh.End();
        }

        /// <summary>It has no cracks any more: it is whole again, or gone.</summary>
        internal void Forget()
        {
            foreach (var mesh in meshes.Values) mesh.Dispose();
            meshes.Clear();
            causes.Clear();
            stale.Clear();
            open.Clear();
            lines?.Dispose();
            last = default; madeWith = default;
            cut = null; outsides = null; finding = null; searching = null; map = null; lines = null; ends = null; of = null; with = null;
        }

        /// <inheritdoc />
        public void Dispose() => Forget();
    }
}
