// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// The pieces of a baked building that a blade went through. What a building breaks into is cut beforehand, but a saw leaves a slot
    /// where it is drawn: a piece in its way is cut into bits while the game runs, and is those bits from then on.
    /// </summary>
    sealed class SawnPieces
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        // What a piece was made of from some time on. (Those before the last are kept for a recording that may still show them.)
        readonly struct Made
        {
            public readonly float came;
            public readonly List<SawnBit> bits;

            public Made(float came, List<SawnBit> bits) => (this.came, this.bits) = (came, bits);
        }

        readonly Dictionary<int, List<Made>> all = new();
        readonly HashSet<SawnBit> everMade = new();

        /// <summary>Initializes a new instance of the <see cref="SawnPieces"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal SawnPieces(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Whether there are any.</summary>
        internal bool Any => all.Count > 0;

        /// <summary>Their numbers.</summary>
        internal IEnumerable<int> Numbers => all.Keys;

        /// <summary>Goes up with every change.</summary>
        internal int Changes { get; private set; }

        /// <summary>Whether a piece is sawn now (played back: then). If not it is as it was baked.</summary>
        internal bool Has(int piece) => Has(piece, out _);

        /// <summary>Whether a piece is sawn now (played back: then), and the bits it is made of.</summary>
        internal bool Has(int piece, out List<SawnBit> bits)
        {
            bits = null;
            if (all.Count == 0 || !all.TryGetValue(piece, out var made)) return false;
            if (building.replay == null) { bits = made[^1].bits; return true; }
            for (int i = made.Count - 1; i >= 0 && bits == null; i--) if (building.replay.Shows(made[i].came)) bits = made[i].bits;
            return bits != null;
        }

        /// <summary>From now on a piece is these bits: its weight, its middle and the box round it follow.</summary>
        internal void Put(int piece, List<SawnBit> bits)
        {
            if (!all.TryGetValue(piece, out var made)) all[piece] = made = new List<Made>(1);
            if (building.tapes == 0) made.Clear();
            made.Add(new Made(Time.time, bits));
            everMade.UnionWith(bits);
            float mass = 0f;
            Vector3 moment = Vector3.zero;
            var box = bits[0].bounds;
            foreach (var bit in bits)
            {
                float its = MassOf(bit);
                mass += its;
                moment += bit.centre * its;
                box.Encapsulate(bit.bounds);
            }

            if (pieces.state[piece] == PieceState.Standing) pieces.standingMass += mass - pieces.mass[piece];
            pieces.mass[piece] = mass;
            pieces.centre[piece] = moment / Mathf.Max(1e-6f, mass);
            pieces.sawn[piece] = box;
            Changes++;
        }

        /// <summary>What a bit weighs, kg.</summary>
        internal float MassOf(SawnBit bit) => bit.volume * pieces.MatterOf(bit.element).density;

        /// <summary>The bits of a piece, or the whole of it as one, in a list to change. False: its mesh cannot be read, or is still being bent.</summary>
        internal bool TryBits(int piece, out List<SawnBit> bits)
        {
            bits = Has(piece, out var its) ? new List<SawnBit>(its) : null;
            if (bits != null || pieces.IsSmaller(piece)) return bits != null;
            int m = pieces.elementOf[piece];
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            var p = pieces.Baked(piece);
            var mesh = building.bendLook.PieceMesh(m);
            bool awaited = mesh == shape.pieceMesh && building.bendLook.IsBent(m);
            if (awaited || !mesh || !RubbleGeometry.TryGet(mesh, out var drawn)) return false;
            var skins = new List<SawnSkin>();
            Take(skins, drawn, p.subMeshSurface, shape.surface, false);
            Take(skins, drawn, p.subMeshInside, shape.inside, false);
            if (building.debris.DecorationOf(e.decoration) is { } decoration && decoration.mesh && RubbleGeometry.TryGet(decoration.mesh, out var lying))
            {
                int k = piece - e.firstPiece;
                for (int i = decoration.firstPart[k]; i < decoration.firstPart[k + 1]; i++)
                    Take(skins, lying, decoration.materials.Length + i, decoration.partMaterials[i], true);
            }

            var whole = SawnBit.Of(m, skins);
            bits = whole == null ? null : new List<SawnBit> { whole };
            return whole != null;

            void Take(List<SawnSkin> to, RubbleGeometry.Drawn from, int sub, int material, bool lies)
            {
                if (sub < 0) return;
                var skin = new SawnSkin(material, lies, from.triangles[sub].Length);
                skin.Add(from, sub, e.toStructure);
                to.Add(skin);
            }
        }

        /// <summary>Whether any of some bits touches a piece, with no slot between them.</summary>
        internal bool Touch(List<SawnBit> bits, int piece)
        {
            if (Has(piece, out var others))
            {
                foreach (var other in others) if (bits.Exists(bit => bit.Touches(other.bounds, other.corners, other))) return true;
                return false;
            }

            var place = structure.elements[pieces.elementOf[piece]].toStructure;
            var own = pieces.BoundsOf(piece);
            var corners = new Vector3[8];
            for (int i = 0; i < corners.Length; i++) corners[i] = place.MultiplyPoint3x4(Geometry.Corner(own, i));
            var box = Geometry.Across(own, place);
            return bits.Exists(bit => bit.Touches(box, corners, null));
        }

        /// <summary>Every piece is as it was baked.</summary>
        internal void Forget()
        {
            foreach (var bit in everMade) bit.Forget();
            everMade.Clear();
            all.Clear();
            pieces.sawn.Clear();
            Changes++;
        }
    }
}
