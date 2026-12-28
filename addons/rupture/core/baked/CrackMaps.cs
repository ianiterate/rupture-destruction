// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Where the shapes of a baked structure can crack, each found once, when something of that shape first cracks. It is found
    /// beside the game: a crack may show a few frames late, but no blow waits for it.
    /// </summary>
    sealed class CrackMaps
    {
        const float Cell = 0.35f;       // m2 of its largest face for each cell, where a shape needs lines of its own
        const float Webs = 50f;         // places in a metre where a web can begin
        const int Fewest = 6, Most = 24, Rings = 5, Rays = 14;
        const int AtOnce = 2;           // are looked for at the same time: the game needs the other threads

        // What a map is of. focus: where a web in glass begins. (Zero for anything else: all of that shape crack along the same lines.)
        readonly struct Wanted
        {
            public readonly int shape;
            public readonly Vector3 scale, focus;

            public Wanted(int shape, Vector3 scale, Vector3 focus)
            {
                this.shape = shape;
                this.scale = scale;
                this.focus = focus;
            }
        }

        // Null: it does not crack.
        readonly Dictionary<Wanted, CrackMap> maps = new();
        readonly Dictionary<Wanted, Task<CrackMap>> finding = new();
        // Of a hundred panes of one size, each has a shape of its own, but they crack along the same lines.
        readonly Dictionary<(int form, Vector3 scale, Vector3 focus, RuptureMaterial matter), Task<(CrackMap map, Vector3[] cells)>> finer = new();
        readonly Dictionary<int, int> forms = new();
        readonly List<Task> running = new();
        readonly HashSet<int> read = new();
        readonly BakedStructure structure;

        /// <summary>Initializes a new instance of the <see cref="CrackMaps"/> class.</summary>
        /// <param name="structure">The structure it is of.</param>
        internal CrackMaps(BakedStructure structure) => this.structure = structure;

        /// <summary>How many it has looked for itself (for the tests).</summary>
        internal int Found { get; private set; }

        /// <summary>The map of a shape.</summary>
        /// <param name="number">The shape's number.</param>
        /// <param name="scale">How large an element of that shape is drawn.</param>
        /// <param name="matter">What it is made of.</param>
        /// <param name="struck">Where it is struck, at that size, in the space of the shape. Null: nothing struck it.</param>
        /// <param name="map">The map, or null if it does not crack.</param>
        /// <returns>False: it is not there yet.</returns>
        internal bool TryGet(int number, Vector3 scale, RuptureMaterial matter, Vector3? struck, out CrackMap map)
        {
            var shape = structure.shapes[number];
            int wanted = CellsOf(Vector3.Scale(shape.bounds.size, Geometry.Abs(scale)));
            bool own = shape.pieces.Length * 2 >= wanted, web = !own && matter.behaviour == BreakBehaviour.Glass;
            // (Rounded, or two that crack in the same place would each have one of their own.)
            var key = new Wanted(number, Rounded(scale, 1000f), web ? Rounded(struck ?? Geometry.Scaled(shape.bounds, scale).center, Webs) : Vector3.zero);
            return maps.TryGetValue(key, out map) || (own ? TryOwn(key, scale, out map) : TryFiner(key, scale, matter, wanted, out map));
        }

        // (What is added makes a plain nought of -0: the two are equal, but a dictionary does not find the one by the other.)
        static Vector3 Rounded(Vector3 v, float to) => new((Mathf.Round(v.x * to) / to) + 0f, (Mathf.Round(v.y * to) / to) + 0f, (Mathf.Round(v.z * to) / to) + 0f);

        // How many cells there should be for a crack to have somewhere to run.
        static int CellsOf(Vector3 size)
        {
            int thin = Geometry.Thinnest(size);
            return Mathf.Clamp(Mathf.RoundToInt(size[(thin + 1) % 3] * size[(thin + 2) % 3] / Cell), Fewest, Most);
        }

        // Along the cuts between the pieces it breaks into.
        bool TryOwn(Wanted key, Vector3 scale, out CrackMap map)
        {
            map = null;
            if (!finding.TryGetValue(key, out var work))
            {
                if (!MayBegin()) return false;
                finding[key] = work = Begin(Find(key.shape, scale));
            }

            if (!work.IsCompleted) return false;
            finding.Remove(key);
            maps[key] = map = ResultOf(work);
            return true;
        }

        // Along lines of its own: it breaks into so few pieces that a crack would have nowhere to run.
        bool TryFiner(Wanted key, Vector3 scale, RuptureMaterial matter, int cells, out CrackMap map)
        {
            map = null;
            var alike = (FormOf(key.shape), key.scale, key.focus, matter);
            if (!finer.TryGetValue(alike, out var work))
            {
                if (!MayBegin()) return false;
                finer[alike] = work = Begin(FindFiner(key.shape, scale, matter, cells, key.focus));
            }

            if (!work.IsCompleted) return false;
            var found = ResultOf(work);
            maps[key] = map = found.map == null ? null : CrackFinder.Between(found, System.Array.ConvertAll(structure.shapes[key.shape].pieces, p => Geometry.Scaled(p.bounds, scale)));
            return true;
        }

        bool MayBegin()
        {
            running.RemoveAll(work => work.IsCompleted);
            return running.Count < AtOnce;
        }

        Task<T> Begin<T>(Task<T> work)
        {
            running.Add(work);
            Found++;
            return work;
        }

        T ResultOf<T>(Task<T> work)
        {
            if (work.Status == TaskStatus.RanToCompletion) return work.Result;
            // (Said once, and that shape does not crack.)
            if (work.Exception != null) Debug.LogException(work.Exception, structure);
            return default;
        }

        bool TryRead(int number, Mesh mesh, out RubbleGeometry.Drawn drawn)
        {
            drawn = null;
            read.Add(number);
            return mesh && RubbleGeometry.TryGet(mesh, out drawn);
        }

        // The same number for shapes that are the same as long as they are whole.
        int FormOf(int number)
        {
            if (forms.TryGetValue(number, out int form)) return form;
            var hash = default(System.HashCode);
            if (TryRead(number, structure.shapes[number].whole, out var drawn))
            {
                foreach (var point in drawn.points) hash.Add(Rounded(point, 1000f));
                foreach (var triangles in drawn.triangles) foreach (int i in triangles) hash.Add(i);
            }

            return forms[number] = hash.ToHashCode();
        }

        Task<CrackMap> Find(int number, Vector3 scale)
        {
            var shape = structure.shapes[number];
            if (!TryRead(number, shape.pieceMesh, out var drawn)) return Task.FromResult<CrackMap>(null);
            var pieces = new List<(Vector3[], int[])>(shape.pieces.Length);
            foreach (var piece in shape.pieces) pieces.Add((drawn.points, piece.subMeshSurface >= 0 ? drawn.triangles[piece.subMeshSurface] : System.Array.Empty<int>()));
            return Work.Run(() => CrackFinder.Of(pieces, scale, 0f));
        }

        Task<(CrackMap map, Vector3[] cells)> FindFiner(int number, Vector3 scale, RuptureMaterial matter, int wanted, Vector3 focus)
        {
            var shape = structure.shapes[number];
            if (!TryRead(number, shape.whole, out var drawn)) return Task.FromResult<(CrackMap, Vector3[])>(default);
            var whole = new MeshSlicer.Part();
            foreach (var triangles in drawn.triangles) foreach (int i in triangles) whole.Outside.Add(Vector3.Scale(drawn.points[i], scale));
            var bounds = Geometry.Scaled(shape.bounds, scale);
            var settings = matter.style.ToSettings(bounds);
            settings.pieces = wanted;
            settings.rings = Mathf.Min(settings.rings, Rings);
            settings.rays = Mathf.Min(settings.rays, Rays);
            settings.of = shape.whole.name;
            bool glass = matter.behaviour == BreakBehaviour.Glass;
            if (glass) settings.focus = focus;
            if (matter.behaviour == BreakBehaviour.Fibrous) settings.axis = (FractureAxis)Geometry.Longest(bounds.size);
            if (!settings.bricks) settings.bricks = Fracture.PlainBond;
            return Work.Run(() => CrackFinder.Finer(whole, bounds, settings, glass));
        }

        /// <summary>Lets go of what was read for it.</summary>
        internal void Forget()
        {
            foreach (int shape in read)
            {
                if (!structure) break;
                RubbleGeometry.Forget(structure.shapes[shape].pieceMesh);
                RubbleGeometry.Forget(structure.shapes[shape].whole);
            }

            read.Clear();
            forms.Clear();
            maps.Clear();
            finding.Clear();
            finer.Clear();
        }
    }
}
