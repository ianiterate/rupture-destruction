// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// How the loose parts of a baked building are shaped and lie: along what each is long, where its middle and its underside
    /// are, and whether it stands or leans.
    /// </summary>
    sealed class PartShapes
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        const float LongerThanWide = 1.5f;      // a part that is so much longer than thick breaks across its length
        const float AlongTheGround = 0.6f;      // the sine of its slope: steeper than this it does not land along its length
        /// <summary>Degrees: a part that leans less than this drops straight back onto its foot.</summary>
        internal const float LeansAway = 20f;
        const float JustLoose = 0.6f;           // s: until then what broke a piece out does not break it again

        /// <summary>Initializes a new instance of the <see cref="PartShapes"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartShapes(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>The box round all a part carries, in its own space (the building's, as it stood).</summary>
        internal Bounds BoxOf(BakedBody body)
        {
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            foreach (int m in body.elements) { var b = structure.elements[m].bounds; low = Vector3.Min(low, b.min); high = Vector3.Max(high, b.max); }
            foreach (int g in body.pieces) { low = Vector3.Min(low, pieces.centre[g]); high = Vector3.Max(high, pieces.centre[g]); }
            Bounds box = default;
            box.SetMinMax(low, high);
            return box;
        }

        /// <summary>Along which axis a box is longest.</summary>
        internal static int LongestAxis(Vector3 size)
        {
            if (size.y >= size.x && size.y >= size.z) return 1;
            return size.x >= size.z ? 0 : 2;
        }

        /// <summary>The side of a box that is neither its longest nor its shortest.</summary>
        internal static float MiddleSide(Vector3 size) => size.x + size.y + size.z - Mathf.Max(size.x, size.y, size.z) - Mathf.Min(size.x, size.y, size.z);

        /// <summary>Whether it is so much longer than thick that it breaks across its length.</summary>
        internal static bool IsLong(Vector3 size) => size[LongestAxis(size)] > LongerThanWide * MiddleSide(size);

        /// <summary>Whether it is nearly as thick as it is long, as a few storeys of a building are: it does not bend and snap like a beam or a wall.</summary>
        internal static bool IsBlock(Vector3 size) => Mathf.Min(size.x, size.y, size.z) > 0.5f * size[LongestAxis(size)];

        /// <summary>Where a piece counts as being when a part is cut: a whole element goes to the side its middle is on.</summary>
        internal Vector3 MiddleOf(BakedBody body, int g)
        {
            int m = pieces.elementOf[g];
            return pieces.elementState[m] == body.id ? structure.elements[m].bounds.center : pieces.centre[g];
        }

        /// <summary>How low a part reaches, by the middles of what it carries, along a direction in its own space.</summary>
        internal float Underside(BakedBody body, Vector3 up)
        {
            float bottom = float.MaxValue;
            foreach (int m in body.elements) bottom = Mathf.Min(bottom, Vector3.Dot(structure.elements[m].bounds.center, up));
            foreach (int g in body.pieces) bottom = Mathf.Min(bottom, Vector3.Dot(pieces.centre[g], up));
            return bottom;
        }

        /// <summary>Whether it lies more or less along the ground, so that it lands in many places at once.</summary>
        internal static bool LiesAlong(BakedBody body, Bounds box, out int axis)
        {
            axis = LongestAxis(box.size);
            Vector3 along = Vector3.zero;
            along[axis] = 1f;
            return IsLong(box.size) && Mathf.Abs(body.transform.TransformDirection(along).y) < AlongTheGround;
        }

        /// <summary>How far it leans off how it stood, degrees.</summary>
        internal float Leans(BakedBody body) => Vector3.Angle(body.transform.up, transform.up);

        /// <summary>How tall a part stands where it lies, m: from its lowest element to its highest.</summary>
        internal float RestHeight(BakedBody body)
        {
            float low = float.MaxValue, high = float.MinValue;
            var t = body.transform;
            foreach (int m in body.elements) { float y = t.TransformPoint(structure.elements[m].bounds.center).y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
            foreach (int g in body.pieces) { float y = t.TransformPoint(pieces.centre[g]).y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
            return high - low;
        }

        /// <summary>From the lowest corner of its box to the highest, m.</summary>
        internal static float HeightOf(BakedBody body, Bounds box)
        {
            var t = body.transform;
            return Mathf.Abs(t.right.y) * box.size.x + Mathf.Abs(t.up.y) * box.size.y + Mathf.Abs(t.forward.y) * box.size.z;
        }

        /// <summary>One of the elements it is of.</summary>
        internal int AnElementOf(BakedBody body)
        {
            if (body.elements.Count > 0) return Only(body.elements);
            using var one = body.pieces.GetEnumerator();
            return one.MoveNext() ? pieces.elementOf[one.Current] : 0;
        }

        /// <summary>What is in a set of one.</summary>
        internal static int Only(HashSet<int> set)
        {
            using var one = set.GetEnumerator();
            one.MoveNext();
            return one.Current;
        }

        /// <summary>Whether a loose body can break: it holds more than one of the pieces it was cut into beforehand, in whole elements or loose.</summary>
        internal bool CanBreak(BakedBody body)
        {
            int count = body.pieces.Count;
            foreach (int m in body.elements)
            {
                if (count > 1) break;
                count += structure.PieceCountOf(m);
            }
            return count > 1;
        }

        /// <summary>
        /// Whether a blow breaks a loose body again though it is a single piece: into its smaller pieces, or to crumbs if it is one of those
        /// (see <see cref="BakedBuilding.rubbleBreaks"/>). Not what has only just come loose, nor steel, nor what was never cut at all.
        /// </summary>
        internal bool CanBreakAgain(BakedBody body)
        {
            if (!building.rubbleBreaks || body.elements.Count > 0 || body.pieces.Count != 1 || building.Clock - body.born < JustLoose) return false;
            int m = pieces.elementOf[Only(body.pieces)];
            return structure.PieceCountOf(m) > 1 && pieces.MatterOf(m).behaviour != BreakBehaviour.Ductile;
        }

        /// <summary>Whether it is one pane of glass, or a piece of one.</summary>
        internal bool IsLonePane(BakedBody body)
        {
            if (body.elements.Count + body.pieces.Count != 1) return false;
            return pieces.Shatters(body.pieces.Count == 1 ? pieces.elementOf[Only(body.pieces)] : Only(body.elements));
        }

        /// <summary>Whether it stands on the foot it came off, and hardly leans.</summary>
        internal bool StillUpright(BakedBody body) => body.onFoot && Leans(body) < LeansAway;
    }
}
