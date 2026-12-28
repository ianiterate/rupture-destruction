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
        List<MeshSlicer.Part.Arrays> cut;       // the pieces the map is of
        Task<CrackMap> finding;
        CrackMap map;
        CrackLines lines;
        float[] ends, of;                       // how far each line is open, at both ends; how cracked each piece is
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
            if (causes.Count > 0 && Find()) Run();
            if (lines == null || held.onBones) return;
            Follow();
            MarkDrawing.FollowLight();
            foreach (var (group, mesh) in meshes)
                if (FrameOf(group, out var frame)) mesh.Draw(frame, target.gameObject.layer);
        }

        bool FrameOf(int group, out Matrix4x4 frame)
        {
            frame = solid.Frame();
            if (group == Whole) return sources.shown && sources.shown.enabled && !sources.shown.forceRenderingOff;
            for (int i = 0; i < held.objects.Length; i++)
            {
                if (held.groupOf[i] != group || !held.objects[i]) continue;
                frame = held.PlaceOf(i);
                return held.objects[i].activeInHierarchy;
            }

            return false;
        }

        // Whether the lines are known. They are looked for when it first cracks, beside the game.
        bool Find()
        {
            if (map != null) return true;
            if (cutting.arrays == null) return false;
            if (finding == null)
            {
                cut = cutting.arrays;
                var outsides = new List<(Vector3[], int[])>(cut.Count);
                for (int i = 0; i < cut.Count; i++) outsides.Add(OutsideOf(i));
                float gap = target.crackWidth;
                finding = Work.Run(() => CrackFinder.Of(outsides, Vector3.one, gap));
            }

            if (!finding.IsCompleted) return false;
            if (finding.Status != TaskStatus.RanToCompletion) Debug.LogException(finding.Exception, target);
            map = finding.Status == TaskStatus.RanToCompletion ? finding.Result : new CrackMap { at = System.Array.Empty<Vector3>(), seams = System.Array.Empty<CrackMap.Seam>(), first = new int[1], meeting = System.Array.Empty<int>() };
            finding = null;
            ends = CrackSpread.None(map);
            of = new float[cut.Count];
            with = new int[map.seams.Length];
            System.Array.Fill(with, Loose);
            return true;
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
            lines?.Dispose();
            lines = CrackLines.Of(map, ends, style, salt, Matrix4x4.identity, up, target.crackWidth);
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
            foreach (int group in stale) Make(group);
            stale.Clear();
        }

        void Make(int group)
        {
            MarkMesh.Begin();
            for (int s = 0; s < with.Length; s++) if (with[s] == group) MarkMesh.Add(lines, s, s + 1);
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
            lines?.Dispose();
            last = default;
            cut = null; finding = null; map = null; lines = null; ends = null; of = null; with = null;
        }

        /// <inheritdoc />
        public void Dispose() => Forget();
    }
}
