// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>The parts of a baked building the strain is worked out for: a whole element, or a piece of a floor or of one that is cracked or cut.</summary>
    sealed class StrainParts
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly PieceHeat heat;

        // How much glass takes part in carrying: next to nothing, until what stands beside it goes.
        const float GlassStiffness = 0.02f;
        const float MostSideways = 0.4f;      // a face passes weight on sideways at best this well (shear)
        const float Unmoved = 100f;           // how much stiffer a foundation is than what stands on it
        /// <summary>Per piece its part, and per part its element (from 0) or piece (~piece).</summary>
        internal int[] partOf, partSource;
        /// <summary>How far a part gives, for a square metre of a face across each axis: it is squeezed along y and bent across x and z.</summary>
        internal Vector3[] elementGive, pieceGive;
        /// <summary>Per piece: its level section, m2.</summary>
        internal float[] pieceSection;
        /// <summary>Per piece: the face it stands on the ground with, m2.</summary>
        internal float[] groundArea;
        int[] partRoot, partNumber;
        bool[] rootHeld;

        /// <summary>Initializes a new instance of the <see cref="StrainParts"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal StrainParts(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            heat = building.heat;
        }

        /// <summary>Whether it has been measured.</summary>
        internal bool HasBegun => elementGive != null;

        /// <summary>What each part is like, as baked.</summary>
        internal void Measure()
        {
            var s = structure;
            int elements = s.elements.Length, count = s.pieceCount;
            elementGive = new Vector3[elements]; pieceGive = new Vector3[count];
            pieceSection = new float[count]; groundArea = new float[count];
            partOf = new int[count]; partSource = new int[count];
            for (int m = 0; m < elements; m++)
            {
                var e = s.elements[m];
                var shape = s.shapes[e.shape];
                float stiff = Stiffness(m);
                float scale = Mathf.Abs(e.toStructure.determinant);
                elementGive[m] = GiveOf(e.bounds.size, e.bounds.size, stiff);
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    int g = e.firstPiece + k;
                    Vector3 size = Geometry.Across(shape.pieces[k].bounds, e.toStructure).size;
                    pieceGive[g] = GiveOf(size, e.bounds.size, stiff);
                    pieceSection[g] = shape.pieces[k].volume * scale / Mathf.Max(0.01f, size.y);
                    if (e.anchor) groundArea[g] = pieceSection[g] * Unmoved;
                }
            }
            foreach (var l in s.links) if (l.b < 0) groundArea[l.a] += l.area;
        }

        // A long thin plate bends easily, a block hardly: by the square of how thick it is for its length. (Of the whole
        // element: the pieces of a plate together bend as far as the plate.)
        static Vector3 GiveOf(Vector3 size, Vector3 of, float stiff)
        {
            return new Vector3(size.x * 0.5f * Sideways(of.y, of.x) / stiff, size.y * 0.5f / stiff, size.z * 0.5f * Sideways(of.y, of.z) / stiff);
        }

        /// <summary>How much worse than straight down weight goes sideways through an element so high and so long.</summary>
        internal static float Sideways(float high, float length) => 1f / Mathf.Clamp(high * high / Mathf.Max(1e-4f, length * length), 1e-4f, MostSideways);

        /// <summary>How stiff what an element is made of is, against concrete.</summary>
        internal float Stiffness(int m)
        {
            var physical = pieces.MatterOf(m);
            return physical.behaviour == BreakBehaviour.Glass ? GlassStiffness : Mathf.Max(0.01f, physical.compressive / 30e6f);
        }

        /// <summary>How far a part gives across an axis. What is hot gives more, and leaves some of its load to those beside it.</summary>
        internal float Give(int part, int axis)
        {
            int from = partSource[part];
            float give = from >= 0 ? elementGive[from][axis] : pieceGive[~from][axis];
            return heat.strength == null ? give : give / Mathf.Max(0.1f, heat.strength[pieces.FirstOf(from)]);
        }

        /// <summary>Gives every part of the building its number: as it was baked, or as it stands now. Returns how many there are.</summary>
        internal int Number(bool asBaked)
        {
            int parts = 0;
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                var (first, end) = structure.PiecesOf(m);
                bool whole = !pieces.flat[m] && (asBaked || pieces.elementState[m] == ElementStanding);
                if (whole) partSource[parts] = m;
                for (int g = first; g < end; g++)
                {
                    if (whole) partOf[g] = parts;
                    else if (!asBaked && pieces.state[g] != Standing) partOf[g] = -1;
                    else { partSource[parts] = ~g; partOf[g] = parts++; }
                }
                if (whole) parts++;
            }
            return parts;
        }

        /// <summary>Every piece is a part of its own. Returns how many there are.</summary>
        internal int NumberPieces()
        {
            for (int g = 0; g < partOf.Length; g++) { partOf[g] = g; partSource[g] = ~g; }
            return partOf.Length;
        }

        /// <summary>What the parts are, as they are numbered now.</summary>
        internal int[] SourcesOf(int parts)
        {
            var from = new int[parts];
            System.Array.Copy(partSource, from, from.Length);
            return from;
        }

        /// <summary>Leaves out the parts with no way to the ground over whole joints and numbers the rest again. Returns how many are left.</summary>
        internal int KeepHeld(int parts, bool asBaked)
        {
            if (partRoot == null || partRoot.Length < structure.pieceCount)
            {
                partRoot = new int[structure.pieceCount];
                partNumber = new int[structure.pieceCount];
                rootHeld = new bool[structure.pieceCount];
            }
            FindRoots(parts, asBaked);
            int kept = 0;
            for (int i = 0; i < parts; i++)
            {
                partNumber[i] = rootHeld[RootOf(i)] ? kept++ : -1;
                if (partNumber[i] >= 0) partSource[partNumber[i]] = partSource[i];
            }

            if (kept == parts) return parts;
            for (int g = 0; g < partOf.Length; g++) if (partOf[g] >= 0) partOf[g] = partNumber[partOf[g]];
            return kept;
        }

        // Which parts hang together over whole joints, by the root they have in common, and which roots reach the ground.
        void FindRoots(int parts, bool asBaked)
        {
            for (int i = 0; i < parts; i++) { partRoot[i] = i; rootHeld[i] = false; }
            for (int i = 0; i < links.a.Length; i++)
            {
                int a = partOf[links.a[i]], b = partOf[links.b[i]];
                if (a >= 0 && b >= 0 && a != b && (asBaked || !links.broken[i])) partRoot[RootOf(a)] = RootOf(b);
            }

            for (int g = 0; g < partOf.Length; g++) if (groundArea[g] > 0f && partOf[g] >= 0) rootHeld[RootOf(partOf[g])] = true;
        }

        int RootOf(int part)
        {
            while (partRoot[part] != part) part = partRoot[part] = partRoot[partRoot[part]];
            return part;
        }
    }
}
