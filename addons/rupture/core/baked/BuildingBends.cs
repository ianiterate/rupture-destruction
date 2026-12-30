// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Draws the steel of a baked building that is bent (see <see cref="PieceBends"/>), each element with a mesh of its own, whole or in pieces.</summary>
    sealed class BuildingBends : System.IDisposable
    {
        const int MostAFrame = 4;           // elements whose mesh is bent further in a frame
        const int MostMade = 1;             // of those, how many bend for the first time: they need a mesh of their own

        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly PieceBends bends;

        // The meshes of one element. Each is made when it is first drawn so.
        sealed class Meshes
        {
            public PieceBends.Bent bent;
            public BentMesh whole, inPieces;
            public Task<BentCut> cutting;
        }

        readonly Dictionary<int, Meshes> all = new();
        readonly List<int> gone = new();
        int making;                         // this frame
        int next;                           // the first whose turn it is: there were more to bend than one frame has time for

        /// <summary>Initializes a new instance of the <see cref="BuildingBends"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingBends(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            sections = building.sections;
            bodies = building.bodies;
            bends = building.bends;
        }

        BakedShape ShapeOf(int m) => structure.shapes[structure.elements[m].shape];

        bool Shown(int m, out Meshes meshes) => all.TryGetValue(m, out meshes) && (building.replay == null || building.replay.Shows(meshes.bent.born));

        /// <summary>The mesh of an element that is bent and drawn whole. Null: it is drawn as the shape it is of.</summary>
        internal BentMesh Whole(int m) => all.Count > 0 && Shown(m, out var meshes) ? meshes.whole : null;

        /// <summary>The same for its pieces: a mesh with the parts that its shape's own has.</summary>
        internal BentMesh InPieces(int m) => all.Count > 0 && Shown(m, out var meshes) ? meshes.inPieces : null;

        /// <summary>What a whole element is drawn from now.</summary>
        internal Mesh WholeMesh(int m) => Whole(m) is { } bent ? bent.Mesh : ShapeOf(m).whole;

        /// <summary>Whether an element is bent, or about to be drawn so.</summary>
        internal bool IsBent(int m) => bends.All.TryGetValue(m, out var bent) && bent.shape.IsBent;

        /// <summary>What its pieces are drawn from now.</summary>
        internal Mesh PieceMesh(int m) => InPieces(m) is { } bent ? bent.Mesh : ShapeOf(m).pieceMesh;

        /// <summary>Goes up with every change in how an element is bent. 0: it is not.</summary>
        internal int ChangesOf(int m) => all.Count > 0 && Shown(m, out var meshes) ? meshes.bent.shape.Changes : 0;

        /// <summary>What lies on an element, moved along with it.</summary>
        /// <param name="m">The element.</param>
        /// <param name="corners">What lies on it as it was made, in the building's own space.</param>
        internal MarkCorner[] Along(int m, MarkCorner[] corners)
        {
            if (all.Count == 0 || !Shown(m, out var meshes)) return corners;
            var bent = meshes.bent;
            var moved = new MarkCorner[corners.Length];
            for (int i = 0; i < moved.Length; i++)
            {
                moved[i] = corners[i];
                Vector3 at = bent.toOwn.MultiplyPoint3x4(corners[i].at), to = bent.shape.Moved(at);
                moved[i].at = bent.toBuilding.MultiplyPoint3x4(to);
                moved[i].normal = bent.toBuilding.MultiplyVector(bent.shape.Faced(at, to, bent.toOwn.MultiplyVector(corners[i].normal).normalized)).normalized;
            }

            return moved;
        }

        /// <summary>Every frame: what is bent is brought to where it is bent to, and drawn where it is.</summary>
        internal void Draw(Matrix4x4 root)
        {
            if (bends.All.Count == 0 && all.Count == 0) return;
            using var perf = RupturePerf.Measure("Bends.Draw");
            if (building.replay == null) bends.Step(Time.deltaTime);
            making = 0;
            int made = 0, turn = 0, first = next;
            next = 0;
            foreach (var bent in bends.All.Values)
            {
                turn++;
                if (!bent.shape.IsBent) continue;
                if (!all.TryGetValue(bent.element, out var meshes)) all[bent.element] = meshes = new Meshes { bent = bent };
                bool broken = IsBroken(bent.element);
                if (Follow(meshes, broken, turn > first && made < MostAFrame) && ++made == MostAFrame) next = turn;
                if (!Shown(bent.element, out _)) continue;
                if (broken) DrawPieces(meshes, root);
                else DrawWhole(meshes, root);
            }

            if (building.tapes == 0 && building.replay == null) DropGone();
        }

        bool IsBroken(int m) => building.replay?.InPieces(m) ?? pieces.elementState[m] == ElementBroken;

        // Returns whether that took time. (What was drawn bent is never straight again for want of it.)
        bool Follow(Meshes meshes, bool broken, bool mayMake)
        {
            int m = meshes.bent.element;
            ref var mesh = ref broken ? ref meshes.inPieces : ref meshes.whole;
            if (mesh == null)
            {
                // (What was drawn bent already does not wait: it would be straight for a moment.)
                if ((!mayMake || making >= MostMade) && meshes.whole == null) return false;
                var from = broken ? ShapeOf(m).pieceMesh : ShapeOf(m).whole;
                if (!from || !from.isReadable || !IsCut(meshes, from, broken, out var cut)) return false;
                making++;
                mesh = new BentMesh(cut, meshes.bent.scale, meshes.bent.shape);
                sections.Open(structure.elements[m].section);
                pieces.changes++;       // (what stands is gathered anew, without it)
                mesh.Follow();
                // (It is never whole again, but in a playback of what was.)
                if (broken && building.tapes == 0) { meshes.whole?.Dispose(); meshes.whole = null; }
                return true;
            }

            return mayMake && mesh.Follow();
        }

        // A beam has eight corners and nothing to bend with. Its pieces are short: they go along as they are.
        static bool IsCut(Meshes meshes, Mesh from, bool broken, out BentCut cut)
        {
            var bent = meshes.bent;
            cut = broken ? new BentCut(from, bent.scale, true) : null;
            if (broken) return true;
            meshes.cutting ??= BentCut.ToBow(from, bent.scale, bent.shape.Axis, bent.shape.Length);
            if (!meshes.cutting.IsCompleted) return false;
            // (Told of once, and it then bends with the corners it has.)
            if (meshes.cutting.IsFaulted) Debug.LogException(meshes.cutting.Exception);
            cut = meshes.cutting.IsFaulted ? new BentCut(from, bent.scale, true) : meshes.cutting.Result;
            meshes.cutting = null;
            return true;
        }

        void DrawWhole(Meshes meshes, Matrix4x4 root)
        {
            int m = meshes.bent.element;
            if (meshes.whole == null || !FrameOf(true, m, root, out var frame)) return;
            var materials = ShapeOf(m).wholeMaterials;
            for (int sub = 0; sub < materials.Length; sub++) DrawPart(meshes.whole.Mesh, sub, materials[sub], frame * structure.elements[m].toStructure);
        }

        void DrawPieces(Meshes meshes, Matrix4x4 root)
        {
            if (meshes.inPieces == null) return;
            var e = structure.elements[meshes.bent.element];
            var shape = structure.shapes[e.shape];
            for (int k = 0; k < shape.pieces.Length; k++)
            {
                if (!FrameOf(false, e.firstPiece + k, root, out var frame) || building.sawn.Has(e.firstPiece + k)) continue;
                var p = shape.pieces[k];
                if (p.subMeshSurface >= 0) DrawPart(meshes.inPieces.Mesh, p.subMeshSurface, shape.surface, frame * e.toStructure);
                if (p.subMeshInside >= 0) DrawPart(meshes.inPieces.Mesh, p.subMeshInside, shape.inside, frame * e.toStructure);
            }
        }

        void DrawPart(Mesh mesh, int sub, int number, Matrix4x4 at)
        {
            var material = number >= 0 && number < structure.materials.Length ? structure.materials[number] : null;
            if (material) Graphics.RenderMesh(new RenderParams(material) { shadowCastingMode = building.shadows, receiveShadows = true, layer = building.layer }, mesh, sub, at);
        }

        // Where an element or a piece is drawn: with the building or with the body it rides. False if it is gone.
        bool FrameOf(bool ofElement, int index, Matrix4x4 root, out Matrix4x4 frame)
        {
            if (building.replay != null) return building.replay.FrameOf(ofElement, index, root, out frame, out _);
            int state = ofElement ? pieces.elementState[index] : pieces.state[index];
            bool rides = state >= 0 && bodies.all[state] && bodies.all[state].active;
            frame = rides ? bodies.all[state].Frame : root;
            return rides || state == Standing;
        }

        void DropGone()
        {
            foreach (int m in all.Keys) if (IsGone(m)) gone.Add(m);
            foreach (int m in gone)
            {
                Dispose(all[m]);
                all.Remove(m);
                bends.Drop(m);
            }

            gone.Clear();
        }

        bool IsGone(int m)
        {
            if (pieces.elementState[m] != ElementBroken) return pieces.elementState[m] == Gone;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] != Gone) return false;
            return true;
        }

        static void Dispose(Meshes meshes)
        {
            meshes.whole?.Dispose();
            meshes.inPieces?.Dispose();
        }

        /// <summary>Nothing is bent any more.</summary>
        internal void Forget() => Dispose();

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var meshes in all.Values) Dispose(meshes);
            all.Clear();
        }
    }
}
