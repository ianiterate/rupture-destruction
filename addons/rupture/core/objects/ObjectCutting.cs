// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Rupture
{
    /// <summary>The pieces an object is cut into: ahead of any blow and beside the game, or round the point struck, or taken from a cut that was saved.</summary>
    sealed class ObjectCutting
    {
        readonly BreakableObject target;
        readonly Transform transform;
        readonly ObjectSolid solid;
        readonly ObjectSources sources;
        readonly PieceLooks looks;
        readonly CutPattern pattern;

        // How much the pieces crowd round the point struck when it is cut at the blow.
        const float BlowBias = 0.6f;
        /// <summary>The cut being made beside the game. Null: none is.</summary>
        internal Task<CutPieces> work;
        // The hulls' colliders being cooked on a worker: waited for before the hulls are used or destroyed.
        Task cooking;
        /// <summary>Per piece: what it is drawn from, and what it collides as (null: too flat for a hull).</summary>
        internal List<Mesh> meshes, hulls;
        /// <summary>Per piece: its name.</summary>
        internal string[] names;
        /// <summary>Per piece: where it is, how big, and what it wears. Null: it is not cut.</summary>
        internal List<MeshSlicer.Part.Arrays> arrays;
        /// <summary>Per piece: those it shares a face with.</summary>
        internal List<int>[] neighbours;
        /// <summary>Per piece: what it is cut from when it breaks again. Null: from its mesh.</summary>
        internal List<CutBody> bodies;
        /// <summary>Per piece of a skinned mesh: the bone that carries it. Null: not worked out yet.</summary>
        internal int[] bones;
        /// <summary>The cut's meshes are the asset's, not this object's to destroy.</summary>
        internal bool isBaked;

        /// <summary>Initializes a new instance of the <see cref="ObjectCutting"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal ObjectCutting(BreakableObject target)
        {
            this.target = target;
            transform = target.transform;
            solid = target.Solid;
            sources = target.Sources;
            looks = target.Looks;
            pattern = target.Pattern;
        }

        /// <summary>Whether it is cut before any blow: a skinned mesh only in its rest pose (see skinnedCut).</summary>
        internal bool CutsAhead => target.cutAhead && solid.CutSource(out _, out _);

        /// <summary>Cut, and its hulls cooked: a break now costs only making the pieces.</summary>
        internal bool Ready => target.HasBrokenVersion || (arrays != null && (cooking == null || cooking.IsCompleted));

        /// <summary>Ahead of any blow: with the pieces that were saved, or cut in the background.</summary>
        internal void Prepare()
        {
            if (!UseBaked() && CutsAhead) Start(target.focus, target.focusStrength);
        }

        /// <summary>Cuts the mesh in the background: centre and bias say where the pieces crowd (the mesh's space).</summary>
        internal void Start(Vector3 centre, float bias)
        {
            var mesh = solid.Source;
            if (!mesh || !mesh.isReadable) return;
            // Cut at its real size (its scale taken in), so a stretched object gets pieces of an even shape,
            // in metres, with UVs in metres as the building's pieces have.
            var cutFrom = sources.Body(mesh, solid.Scale);
            var settings = pattern.SettingsFor(cutFrom.bounds, Vector3.Scale(centre, solid.Scale), bias);
            float gap = target.crackWidth;
            var skin = solid.restCut ? (mesh.vertices, mesh.boneWeights, solid.Scale) : default;
            work = CutQueue.Add(() => RestPose.WithBones(Cut(cutFrom, settings, Matrix4x4.identity, gap), skin));
        }

        /// <summary>
        /// Sees to it that it is cut or being cut, round the point struck if it was not cut ahead. False: its mesh cannot be read
        /// (said once in Awake).
        /// </summary>
        internal bool StartAround(Vector3 point)
        {
            if (solid.skinned && !solid.restCut && !solid.posed) solid.Pose();
            if (work == null && arrays == null) Start(transform.InverseTransformPoint(point), BlowBias);
            return work != null || arrays != null;
        }

        /// <summary>If it still waits for its turn to be cut, it is next.</summary>
        internal void Hurry()
        {
            if (work != null) CutQueue.First(work);
        }

        /// <summary>Sees to it that it is cut, round the point struck if it was not cut ahead, and waits for it. False: it cannot be cut.</summary>
        internal bool Complete(Vector3 point)
        {
            if (!StartAround(point)) return false;
            if (arrays == null)
            {
                // A cut that failed is reported by Finish, not thrown into whoever struck it.
                try { CutQueue.Now(work); }
                catch (System.AggregateException)
                {
                    // Reported by Finish, which reads the task's fault.
                }

                Finish();
            }

            return arrays.Count > 0;
        }

        // The pieces' mesh arrays, cracks opened by gap (the mesh's own units), and which touch which. Thread-safe.
        static CutPieces Cut(CutBody from, FractureSettings settings, Matrix4x4 uvFrame, float gap)
        {
            var cells = from.Cut(settings);
            // (Which touch which is seen on the cells as cut, before the cracks are opened.)
            var neighbours = Fracture.Touching(cells.ConvertAll(c => c.whole), from.bounds);
            var arrays = from.Shape(cells, uvFrame, gap);
            return new CutPieces { arrays = arrays, neighbours = neighbours, bodies = from.again ? cells.ConvertAll(from.Of) : null };
        }

        /// <summary>The cut that was made beside the game, once it is done.</summary>
        internal void Take()
        {
            if (work != null && work.IsCompleted && arrays == null) Finish();
        }

        // The cut is done: make the meshes now, and cook their colliders in the background, so a break later
        // costs only making objects.
        void Finish()
        {
            using var timed = RupturePerf.Measure("Object.FinishCut");
            if (work.IsFaulted)
            {
                Debug.LogWarning($"{target.name}: could not be cut ({work.Exception?.GetBaseException().Message}). Is its mesh closed?", target);
                arrays = new List<MeshSlicer.Part.Arrays>();
                neighbours = System.Array.Empty<List<int>>();
                return;
            }

            arrays = work.Result.arrays;
            foreach (var a in arrays) looks.Look.Give(a);
            neighbours = work.Result.neighbours;
            bones = work.Result.bones;
            bodies = work.Result.bodies;
            meshes = new List<Mesh>(arrays.Count);
            hulls = new List<Mesh>(arrays.Count);
            for (int i = 0; i < arrays.Count; i++)
            {
                var a = arrays[i];
                meshes.Add(a.ToMesh($"{target.name} piece {i}"));
                var hull = a.hull.Length >= 4 ? a.HullMesh($"{target.name} piece {i}") : null;
                hulls.Add(hull);
                MadeMeshes.Take(meshes[i]);
                MadeMeshes.Take(hull);
                // The meshes hold it all from here: an object that stands waiting keeps only what a break reads.
                a.Lighten();
            }
            work = null;   // and with it the solid it was cut from
            Cook();
        }

        // The colliders of its hulls are made off the main thread, so that a break need not. What the pieces are drawn as goes to
        // the graphics card now too, and not in the frame of the break.
        void Cook()
        {
            names = new string[meshes.Count];
            for (int i = 0; i < names.Length; i++) if (meshes[i]) names[i] = meshes[i].name;
            PieceDrawing.Ready(meshes, i => looks.Wear(arrays[i]));
            var cook = new List<EntityId>();
            foreach (var h in hulls) if (h) cook.Add(h.GetEntityId());
            cooking = Work.Run(() => { foreach (var id in cook) Physics.BakeMesh(id, true, HullBaker.Cooking); });
        }

        /// <summary>The colliders of its pieces are ready from here on.</summary>
        internal void WaitForCooking()
        {
            if (cooking == null) return;
            try { cooking.Wait(); }
            catch (System.AggregateException)
            {
                // An uncooked hull is cooked when its collider is made.
            }
            cooking = null;
        }

        // Takes the saved pieces as its cut. False when it has none, or they do not fit it (said once).
        bool UseBaked()
        {
            if (!target.baked || (solid.skinned && !solid.restCut)) return false;
            var mesh = solid.Source;
            if (!mesh) return false;
            if (!target.baked.Fits(mesh, solid.Scale))
            {
                Debug.LogWarning($"{target.name}: its saved cut {target.baked.name} was made for another mesh or scale, so it is cut again in play. Press Save Cut on it.", target);
                return false;
            }
            int n = target.baked.Count;
            meshes = new List<Mesh>(target.baked.meshes);
            hulls = new List<Mesh>(target.baked.hulls);
            arrays = new List<MeshSlicer.Part.Arrays>(n);
            neighbours = new List<int>[n];
            for (int i = 0; i < n; i++)
            {
                // Only what a break reads: where the piece is, how big, and which materials it wears.
                arrays.Add(new MeshSlicer.Part.Arrays
                {
                    vertices = Corners(target.baked.meshes[i].bounds), slots = target.baked.slots[i], volume = target.baked.volumes[i],
                    layers = target.baked.LayersOf(i, out var layers) ? layers : null, bare = i < target.baked.ownVertices.Length ? target.baked.ownVertices[i] : 0
                });
                int from = target.baked.neighbourStart[i], to = target.baked.neighbourStart[i + 1];
                var list = new List<int>(to - from);
                for (int k = from; k < to; k++) list.Add(target.baked.neighbours[k]);
                neighbours[i] = list;
            }
            isBaked = true;
            // (A player build has the hulls cooked already: there this is done at once.)
            Cook();
            return true;
        }

        /// <summary>
        /// A piece's points, in the object's space at real size (a saved cut keeps them in its meshes). (A piece's own arrays are
        /// let go once its mesh is made: the mesh is then where its points are.) (Without the decoration on it: an object does not
        /// stand on its icing.)
        /// </summary>
        internal Vector3[] VerticesOf(int i)
        {
            var a = arrays[i];
            var corners = isBaked || a.vertices == null ? meshes[i].vertices : a.vertices;
            return a.bare > 0 && a.bare < corners.Length ? corners[..a.bare] : corners;
        }

        static Vector3[] Corners(Bounds b)
        {
            var corners = new Vector3[8];
            for (int i = 0; i < corners.Length; i++) corners[i] = Geometry.Corner(b, i);
            return corners;
        }

        /// <summary>The pieces as they would be cut ahead now, made at once (the editor's preview).</summary>
        internal List<MeshSlicer.Part.Arrays> PreviewCut()
        {
            if (!solid.CutSource(out var mesh, out var scale) || !mesh.isReadable) return new List<MeshSlicer.Part.Arrays>();
            return CutNow(sources.Body(mesh, scale), scale).arrays;
        }

        /// <summary>The same, with which piece touches which: what the Editor saves as the object's cut. Null: it cannot be cut.</summary>
        internal CutPieces CutToSave()
        {
            if (!solid.CutSource(out var mesh, out var scale) || !mesh.isReadable) return null;
            return CutNow(sources.Body(mesh, scale), scale);
        }

        // The cut as it would be made ahead now, with its inside UVs, made at once.
        CutPieces CutNow(CutBody from, Vector3 scale)
        {
            var cut = Cut(from, pattern.SettingsFor(from.bounds, Vector3.Scale(target.focus, scale), target.focusStrength), Matrix4x4.identity, target.crackWidth);
            foreach (var a in cut.arrays) looks.Look.Give(a);
            return cut;
        }

        /// <summary>Its shape is another: the pieces it was cut into are not its any more.</summary>
        internal void Drop()
        {
            solid.ForgetShape();
            // (A saved cut is an asset: let go, never destroyed.)
            if (isBaked) { WaitForCooking(); meshes = null; hulls = null; }
            isBaked = false;
            Forget();
        }

        /// <summary>
        /// Its cut is over: it is destroyed itself, or it is skinned and was cut in the pose it was struck in, so the next blow
        /// cuts it anew. (Pieces still in the scene keep their meshes for as long as they are there. A saved cut's are the
        /// asset's.)
        /// </summary>
        internal void Forget()
        {
            WaitForCooking();
            if (work != null) CutQueue.Drop(work);
            if (meshes != null && !isBaked) foreach (var m in meshes) MadeMeshes.Give(m);
            if (hulls != null && !isBaked) foreach (var m in hulls) MadeMeshes.Give(m);
            meshes = null; hulls = null; arrays = null; neighbours = null; work = null; bones = null; bodies = null;
            solid.ForgetPose();
        }
    }
}
