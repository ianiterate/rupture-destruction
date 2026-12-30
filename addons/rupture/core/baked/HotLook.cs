// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>How a hot building looks: what is hot glows, and a steel column or beam bows as its strength goes, before it gives way (see <see cref="PieceBends"/>).</summary>
    sealed class HotLook
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceHeat heat;
        readonly BuildingBodies bodies;
        readonly PieceBends bends;
        readonly BuildingBends bendLook;
        readonly BuildingHeat heater;

        const int MostGlowing = 600;          // draws a frame: the rest does without

        // The heat that is written into the mesh of a bent element: its ends sit in what is colder.
        sealed class Warmth
        {
            public Vector2[] of;
            public float shown = float.NegativeInfinity;
            public int refined;
        }

        readonly Dictionary<int, Warmth> warmths = new();
        int glowing;

        /// <summary>Initializes a new instance of the <see cref="HotLook"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal HotLook(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
            heat = building.heat;
            bodies = building.bodies;
            bends = building.bends;
            bendLook = building.bendLook;
            heater = building.heater;
        }

        /// <summary>Every frame, before what is bent is drawn: what is warm bends as far as its strength has gone.</summary>
        internal void Bend()
        {
            foreach (int part in heater.warm) bends.Heated(pieces.ElementOf(part));
        }

        /// <summary>Every frame, after that: what is hot glows.</summary>
        internal void Draw(Matrix4x4 root)
        {
            if (heater.warm.Count == 0 || building.heatGlow <= 0f || heater.hottest < HeatGlow.From) return;
            glowing = 0;
            foreach (int part in heater.warm) if (glowing < MostGlowing) DrawGlow(part, root);
        }

        // Where what is in a state is drawn: with the building or with the body it rides. False if it is gone.
        bool FrameOf(int state, Matrix4x4 root, out Matrix4x4 frame)
        {
            bool rides = state >= 0 && bodies.all[state] && bodies.all[state].active;
            frame = rides ? bodies.all[state].Frame : root;
            return rides || state == Standing || state == ElementBroken;
        }

        void DrawGlow(int part, Matrix4x4 root)
        {
            int first = pieces.FirstOf(part), m = pieces.ElementOf(part);
            float hot = heat.of[first];
            if (part >= 0 && pieces.elementState[m] != ElementBroken) { if (hot >= HeatGlow.From) GlowWhole(m, root, hot); return; }
            // (A bent beam glows as one, however its pieces differ, until it breaks.)
            if (pieces.elementState[m] != ElementBroken && bendLook.Whole(m) != null) { GlowBeam(m, first, root); return; }
            if (hot < HeatGlow.From) return;
            for (int g = first; g < first + pieces.CountOf(part); g++) GlowPiece(g, root, hot);
        }

        void GlowWhole(int m, Matrix4x4 root, float hot)
        {
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            if (!FrameOf(pieces.elementState[m], root, out var frame)) return;
            var bent = bendLook.Whole(m);
            if (bent != null) Warm(m, bent, hot);
            for (int sub = 0; sub < shape.wholeMaterials.Length; sub++) Glow(bent != null ? bent.Mesh : shape.whole, sub, frame * e.toStructure, bent != null ? 0f : hot);
        }

        // Its pieces have a temperature each: once for all of them, by the hottest.
        void GlowBeam(int m, int piece, Matrix4x4 root)
        {
            var (first, end) = structure.PiecesOf(m);
            float hot = HeatLimits.Cold;
            int hottest = first;
            for (int g = first; g < end; g++) if (heat.of[g] > hot) { hot = heat.of[g]; hottest = g; }
            if (piece == hottest && hot >= HeatGlow.From) GlowWhole(m, root, hot);
        }

        void Warm(int m, BentMesh bent, float hot)
        {
            if (!warmths.TryGetValue(m, out var warmth)) warmths[m] = warmth = new Warmth();
            // (Nobody sees half a degree.)
            if (warmth.refined == bent.Refined && Mathf.Abs(hot - warmth.shown) < 0.5f) return;
            if (warmth.of == null || warmth.of.Length != bent.Points) warmth.of = new Vector2[bent.Points];
            warmth.shown = hot;
            warmth.refined = bent.Refined;
            for (int i = 0; i < warmth.of.Length; i++) warmth.of[i] = new Vector2(HeatLimits.Cold + ((hot - HeatLimits.Cold) * (0.55f + (0.45f * bent.BellyAt(i)))), 0f);
            bent.Mesh.SetUVs(HeatGlow.Channel, warmth.of);
        }

        void GlowPiece(int g, Matrix4x4 root, float hot)
        {
            int m = pieces.elementOf[g];
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            if (pieces.state[g] == Gone || pieces.sawn.ContainsKey(g) || !FrameOf(pieces.state[g], root, out var frame)) return;
            var p = shape.pieces[g - e.firstPiece];
            var mesh = bendLook.PieceMesh(m);
            // (Inside a whole floor nothing of its broken sides shows.)
            if (p.subMeshSurface >= 0) Glow(mesh, p.subMeshSurface, frame * e.toStructure, hot);
            if (p.subMeshInside >= 0 && pieces.elementState[m] == ElementBroken) Glow(mesh, p.subMeshInside, frame * e.toStructure, hot);
        }

        void Glow(Mesh mesh, int sub, Matrix4x4 matrix, float hot)
        {
            HeatGlow.Draw(mesh, sub, matrix, new HeatGlow.Look { heat = hot, strength = building.heatGlow, layer = building.layer });
            glowing++;
        }

        /// <summary>Nothing is warm any more.</summary>
        internal void Forget() => warmths.Clear();
    }
}
