// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Draws what of a baked building is loose or opened up, in as few calls as it can. (Its whole sections are drawn by their own renderers.)</summary>
    sealed class BuildingDraw : System.IDisposable
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly HotLook hotLook;
        readonly BuildingBends bendLook;
        readonly BuildingCracks crackLook;
        readonly BuildingMarks marks;
        readonly SawnPieces sawn;
        readonly SawnLook sawnLook;

        // Which of a building's meshes is drawn: a shape's pieces, a shape whole, or a decoration.
        enum Drawn { Pieces, Whole, Decoration, Smaller }

        // What moves is gathered every frame. What stands is gathered only when a piece left it or an element
        // broke into its pieces, or the building itself was moved.
        readonly DrawBatches moving = new(), standing = new();
        DrawBatches adding;
        int changesDrawn = -1;
        bool standingMerged;
        Matrix4x4 standingRoot;
        Vector3 eye;
        bool haveEye;
        /// <summary>How many calls the last frame took.</summary>
        internal int DrawCalls { get; private set; }
        // Loose and opened-up parts in one mesh per material (see mergeDraws); what cannot be merged is drawn instanced.
        MergedShapes mergedShapes;
        BakedStructure pooledFor;   // whose pool it is: shared with the other buildings of the same bake
        MergedDraw mergedMoving, mergedStanding, merging;
        // Where no compute shader can merge: what moves in a material whose own shader can put pieces in their places (see PlacedDraw).
        PlacedDraw placed;
        bool[] placeable;
        long thing;                 // what is being added: an element by its number, a piece by its number below zero
        // Placed by the processor (on the web above all) each corner costs time and memory. So only parts of few corners are merged
        // there, those that a draw of their own costs more than; and what stands only once nothing has left it for a moment,
        // because every piece that leaves means placing all of the rest anew.
        // (400: measured in a browser. At 1,200 half the calls are left and no more frames, for more memory.)
        internal const int MostCorners = 400;
        const float StandsStill = 0.5f;     // s
        float standingSince;
        // See-through materials stay out of it: they are sorted back to front per draw, against each other and
        // against the dust, and one mesh for all the glass would be sorted as one thing.
        bool[] mergeable;

        /// <summary>Whether what is drawn in a material can be merged: not if it is see-through.</summary>
        /// <param name="material">The material.</param>
        /// <returns>True: it can.</returns>
        internal static bool CanMerge(Material material) => material && material.renderQueue <= (int)RenderQueue.GeometryLast;

        /// <summary>
        /// The graphics card prepares a kind of draw when it first meets it, which can take longer than a frame. So a building
        /// draws one piece of each kind in its first frames, too small to see: not one of them is new in the frame of the first
        /// blow.
        /// </summary>
        int warmFrames = 4;

        /// <summary>Initializes a new instance of the <see cref="BuildingDraw"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingDraw(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            sections = building.sections;
            bodies = building.bodies;
            debris = building.debris;
            hotLook = building.hotLook;
            bendLook = building.bendLook;
            crackLook = building.crackLook;
            marks = building.marks;
            sawn = building.sawn;
            sawnLook = building.sawnLook;
        }

        /// <summary>
        /// Everything that is not a whole section: elements of opened sections, standing pieces of broken elements and what rides
        /// the falling bodies, drawn in one call per mesh part and material.
        /// </summary>
        internal void Draw()
        {
            using var perf = RupturePerf.Measure("Baked.Draw");
            var materials = building.common.Materials;
            Matrix4x4 root = transform.localToWorldMatrix;
            if (building.mergeDraws && mergedShapes == null) BeginMerging(materials);
            hotLook.Bend();
            bendLook.Draw(root);
            hotLook.Draw(root);
            crackLook.Draw(root);
            marks.Draw(root);
            sawnLook.Draw(root);
            if (building.replay == null) KeepStanding(root);
            moving.Clear();
            adding = moving;
            merging = building.mergeDraws ? mergedMoving : null;
            merging?.Begin();
            placed?.Begin();
            GatherMoving(root);
            bool warming = warmFrames > 0;
            var speck = warming ? Warm() : Matrix4x4.zero;
            merging?.End();
            placed?.End();
            // (What is prepared on the graphics card differs between instanced and not, so in the first frames each kind is drawn both ways.)
            DrawCalls = moving.Submit(materials, building.shadows, building.layer, warming, speck);
            SingleDraws = moving.Singles;
            if (building.mergeDraws) DrawCalls += mergedMoving.Draw(materials, building.shadows, building.layer) + (placed?.Draw(materials, building.shadows, building.layer) ?? 0);
            // (Played back, what stands is drawn with what moves.)
            if (building.replay != null) return;
            DrawCalls += standing.Submit(materials, building.shadows, building.layer);
            SingleDraws += standing.Singles;
            if (building.mergeDraws) DrawCalls += mergedStanding.Draw(materials, building.shadows, building.layer);
        }

        /// <summary>How many of the calls of the last frame were for one thing, drawn without instancing (for the tests).</summary>
        internal int SingleDraws { get; private set; }

        // owner: the number of the shape or decoration the mesh is of.
        void Add(int owner, Drawn kind, Mesh mesh, int sub, int material, Matrix4x4 matrix, bool shadow = true)
        {
            long key = ((long)owner << 40) | ((long)sub << 17) | ((long)(material + 1) << 3) | ((long)kind << 1) | (shadow ? 1L : 0L);
            var materials = building.common.Materials;
            if (merging != null && material >= 0 && material < materials.Length && mergeable[material])
            {
                var part = mergedShapes.Find(key & ~1L, mesh, sub);
                if (placed != null && merging == mergedMoving && placeable[material] && part.indexCount > 0 && part.vertexCount <= PlacedDraw.MostCorners)
                {
                    placed.Add(part, thing, key, material, shadow, matrix);
                    return;
                }

                if (part.indexCount > 0 && (merging.OnCard || part.vertexCount <= MostCorners))
                {
                    merging.Add(part, material, shadow, matrix);
                    return;
                }
            }
            adding.Add(key, mesh, sub, material, shadow, materials, matrix);
        }

        void AddElement(int m, Matrix4x4 frame)
        {
            thing = m;
            var mod = structure.elements[m];
            var shape = structure.shapes[mod.shape];
            var matrix = frame * mod.toStructure;
            // (What is bent has a mesh of its own, and is drawn already.)
            if (bendLook.Whole(m) == null) for (int sub = 0; sub < shape.wholeMaterials.Length; sub++) Add(mod.shape, Drawn.Whole, shape.whole, sub, shape.wholeMaterials[sub], matrix);
            AddDecoration(mod.decoration, matrix);
        }

        void AddPiece(int g, Matrix4x4 frame, bool loose)
        {
            if (sawn.Has(g)) return;     // (it has a mesh of its own)
            thing = -1L - g;
            var mod = structure.elements[pieces.elementOf[g]];
            var shape = structure.shapes[mod.shape];
            bool smaller = pieces.IsSmaller(g);
            ref readonly var p = ref (smaller ? ref pieces.Baked(g) : ref shape.pieces[g - mod.firstPiece]);
            var matrix = frame * mod.toStructure;
            // A loose piece's shadow is only worth its cost close by, and for pieces of some size.
            bool shadow = !loose || (pieces.mass[g] >= building.pieceShadowMass && haveEye
                && (matrix.MultiplyPoint3x4(p.centre) - eye).sqrMagnitude < building.pieceShadowDistance * building.pieceShadowDistance);
            if (smaller) { AddSmaller(mod.shape, p, matrix, shadow); return; }
            bool bent = bendLook.InPieces(pieces.elementOf[g]) != null;
            if (p.subMeshSurface >= 0 && !bent) Add(mod.shape, Drawn.Pieces, shape.pieceMesh, p.subMeshSurface, shape.surface, matrix, shadow);
            if (p.subMeshInside >= 0 && !bent) Add(mod.shape, Drawn.Pieces, shape.pieceMesh, p.subMeshInside, shape.inside, matrix, shadow);
            AddDecoration(mod.decoration, g - mod.firstPiece, matrix, shadow);
        }

        // (It has lost its decoration, and is of nothing that bends.)
        void AddSmaller(int number, BakedPiece p, Matrix4x4 matrix, bool shadow)
        {
            var shape = structure.shapes[number];
            if (p.subMeshSurface >= 0) Add(number, Drawn.Smaller, shape.smallerMesh, p.subMeshSurface, shape.surface, matrix, shadow);
            if (p.subMeshInside >= 0) Add(number, Drawn.Smaller, shape.smallerMesh, p.subMeshInside, shape.inside, matrix, shadow);
        }

        /// <summary>What moved is not drawn any more.</summary>
        internal void Forget() => moving.Clear();

        void GatherMoving(Matrix4x4 root)
        {
            // Only a loose piece's shadow depends on where the eye is, and only a building with bodies has any.
            var camera = bodies.all.Count > 0 || building.replay != null ? Camera.main : null;
            haveEye = camera;
            if (camera) eye = camera.transform.position;
            if (building.replay != null)
            {
                GatherReplay(root);
                return;
            }

            foreach (var body in bodies.all)
            {
                if (!body.active) continue;
                Matrix4x4 frame = body.Frame;
                foreach (int m in body.elements) AddElement(m, frame);
                foreach (int g in body.pieces) AddPiece(g, frame, true);
            }
        }

        void BeginMerging(Material[] materials)
        {
            bool onCard = building.mergeOnGpu && MergedCard.IsPossible;
            mergedShapes = MergedPools.Take(structure, onCard);
            pooledFor = structure;
            mergedMoving = new MergedDraw(mergedShapes, onCard);
            mergedStanding = new MergedDraw(mergedShapes, onCard, changesSeldom: true);
            mergeable = System.Array.ConvertAll(materials, CanMerge);
            if (mergedMoving.OnCard || !PlacedTable.IsPossible) return;
            placeable = System.Array.ConvertAll(materials, PlacedTable.IsReadBy);
            if (System.Array.Exists(placeable, can => can)) placed = new PlacedDraw(mergedShapes);
        }

        /// <summary>Lets go of the merged drawings.</summary>
        public void Dispose()
        {
            mergedMoving?.Dispose();
            mergedStanding?.Dispose();
            placed?.Dispose();
            if (mergedShapes != null) MergedPools.Give(pooledFor, mergedShapes);
            mergedMoving = mergedStanding = merging = null;
            placed = null;
            mergedShapes = null;
            pooledFor = null;
            if (BakedBuilding.All.Count > 0) return;
            MergedMesh.ClearSpare();
            InstancedSizes.Forget();
        }

        // Gathers what stands when something of it changed, or when it is to be drawn the other way from now on.
        void KeepStanding(Matrix4x4 root)
        {
            bool changed = changesDrawn != pieces.changes || root != standingRoot;
            if (changed) standingSince = Time.time;
            bool merged = building.mergeDraws && (mergedStanding.OnCard || Time.time - standingSince > StandsStill);
            if (changed || merged != standingMerged) GatherStanding(root, merged);
        }

        // The elements of opened sections that still stand whole, and the standing pieces of broken ones.
        void GatherStanding(Matrix4x4 root, bool merged)
        {
            var s = structure;
            standing.Clear();
            adding = standing;
            standingMerged = merged;
            mergedStanding?.Begin();
            merging = merged ? mergedStanding : null;
            for (int k = 0; k < s.sections.Length; k++)
            {
                if (!sections.sectionOpen[k]) continue;
                foreach (int m in s.sections[k].elements) AddStanding(m, root);
            }
            mergedStanding?.End();
            changesDrawn = pieces.changes;
            standingRoot = root;
        }

        void AddStanding(int m, Matrix4x4 root)
        {
            if (pieces.elementState[m] == ElementStanding) AddElement(m, root);
            if (pieces.elementState[m] != ElementBroken) return;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing) AddPiece(g, root, false);
        }

        // Returns where these specks are, and how small. (Not of no size at all: a draw with nothing in it can be skipped, and then prepares nothing.)
        Matrix4x4 Warm()
        {
            if (--warmFrames == 0) WarmDebris();
            thing = long.MaxValue;      // (a speck is of nothing that is there)
            var speck = Matrix4x4.TRS(transform.TransformPoint(structure.bounds.center), Quaternion.identity, Vector3.one * 0.0005f);
            WarmDecorations(speck, true);
            WarmDecorations(speck, false);
            for (int n = 0; n < structure.shapes.Length; n++)
            {
                if (structure.shapes[n].pieces.Length == 0) continue;
                WarmShape(n, speck, true);
                WarmShape(n, speck, false);
            }

            return speck;
        }

        void WarmShape(int n, Matrix4x4 speck, bool shadow)
        {
            var shape = structure.shapes[n];
            var p = shape.pieces[0];
            if (p.subMeshSurface >= 0) Add(n, Drawn.Pieces, shape.pieceMesh, p.subMeshSurface, shape.surface, speck, shadow);
            if (p.subMeshInside >= 0) Add(n, Drawn.Pieces, shape.pieceMesh, p.subMeshInside, shape.inside, speck, shadow);
            if (shape.smaller.Length > 0) AddSmaller(n, shape.smaller[0], speck, shadow);
            for (int sub = 0; sub < shape.wholeMaterials.Length; sub++) Add(n, Drawn.Whole, shape.whole, sub, shape.wholeMaterials[sub], speck, shadow);
        }

        // The same for the visual debris its materials will be thrown as, once. (Of each kind and not of each shape: every speck
        // holds a place in the scene's debris.)
        void WarmDebris()
        {
            var warmed = new HashSet<(Material, DebrisShape)>();
            foreach (var shape in structure.shapes) Once(debris.RubbleOf(shape), pieces.matter[shape.physical].debris);
            foreach (var element in structure.elements)
                if (debris.DecorationOf(element.decoration) is { } decoration)
                    foreach (int i in decoration.materials) Once(structure.materials[i], pieces.matter[structure.shapes[element.shape].physical].debris);

            void Once(Material material, DebrisShape shape)
            {
                if (material && warmed.Add((material, shape))) RuptureDebris.Warm(material, shape);
            }
        }

        void AddDecoration(int number, Matrix4x4 matrix)
        {
            var decoration = debris.DecorationOf(number);
            if (decoration == null) return;
            for (int sub = 0; sub < decoration.materials.Length; sub++) Add(number, Drawn.Decoration, decoration.mesh, sub, decoration.materials[sub], matrix);
        }

        void AddDecoration(int number, int piece, Matrix4x4 matrix, bool shadow)
        {
            var decoration = debris.DecorationOf(number);
            if (decoration == null) return;
            for (int i = decoration.firstPart[piece]; i < decoration.firstPart[piece + 1]; i++)
                Add(number, Drawn.Decoration, decoration.mesh, decoration.materials.Length + i, decoration.partMaterials[i], matrix, shadow);
        }

        // Every decoration once at no size (see warmFrames).
        void WarmDecorations(Matrix4x4 nothing, bool shadow)
        {
            for (int d = 0; d < structure.decorations.Length; d++)
            {
                var decoration = structure.decorations[d];
                for (int sub = 0; sub < decoration.materials.Length; sub++) Add(d + 1, Drawn.Decoration, decoration.mesh, sub, decoration.materials[sub], nothing, shadow);
            }
        }

        /// <summary>How many corner numbers were drawn last frame in a material, loose or opened up (for the tests).</summary>
        internal int DrawnIn(int material)
        {
            int n = 0;
            // (Played back, what stands is drawn with what moves.)
            foreach (var from in building.replay != null ? new[] { moving } : new[] { standing, moving }) n += from.IndicesOf(material);
            foreach (var draw in building.replay != null ? new[] { mergedMoving } : new[] { mergedStanding, mergedMoving })
                if (draw != null) n += draw.IndicesOf(material);
            return n + (placed?.IndicesOf(material) ?? 0);
        }

        /// <summary>Whether a shader of the game's own puts pieces in their places (for the tests).</summary>
        internal bool IsPlacing => placed != null;

        /// <summary>How many corner numbers were drawn last frame, loose or opened up (for the tests).</summary>
        internal int DrawnNow
        {
            get
            {
                int drawn = 0;
                for (int i = 0; i < structure.materials.Length; i++) drawn += DrawnIn(i);
                return drawn;
            }
        }

        // Everything the tape shows that is not a closed section.
        void GatherReplay(Matrix4x4 root)
        {
            var s = structure;
            for (int m = 0; m < s.elements.Length; m++)
            {
                if (building.replay.Closed(s.elements[m].section)) continue;
                if (building.replay.FrameOf(true, m, root, out var frame, out _)) { AddElement(m, frame); continue; }
                if (!building.replay.InPieces(m)) continue;
                int first = s.elements[m].firstPiece, count = s.PieceCountOf(m);
                for (int g = first; g < first + count; g++)
                    if (building.replay.FrameOf(false, g, root, out frame, out bool loose)) AddPiece(g, frame, loose);
            }

            for (int g = s.pieceCount; g < pieces.state.Length; g++)
                if (building.replay.FrameOf(false, g, root, out var frame, out bool loose)) AddPiece(g, frame, loose);
        }
    }
}
