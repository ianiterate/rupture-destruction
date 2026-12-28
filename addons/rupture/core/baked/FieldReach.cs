// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Where a field is asked what it does to a piece of a building. That is in the middle of the piece, but a field that is smaller
    /// than the piece may be in it and not in its middle: it is asked where the piece comes nearest to it. So one on a corner of a
    /// window or on one stone of a wall breaks what it touches.
    /// </summary>
    sealed class FieldReach
    {
        const int Turns = 4;                    // from the piece to the field and back: enough for all but a hair's breadth

        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        /// <summary>Initializes a new instance of the <see cref="FieldReach"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal FieldReach(BakedBuilding building)
        {
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Whether a field is smaller than an element. If not it is smaller than none of its pieces.</summary>
        internal bool IsInside(RuptureField field, int element) => field.IsSmallerThan(Round(structure.elements[element].bounds.extents));

        /// <summary>Where on an element a field that is smaller than it is asked whether anything gives it cover, world space.</summary>
        internal Vector3 NearestOf(RuptureField field, int element)
        {
            var box = structure.elements[element].bounds;
            return transform.TransformPoint(box.ClosestPoint(transform.InverseTransformPoint(field.CoreAt(transform.TransformPoint(box.center)))));
        }

        /// <summary>Where a field is asked about a piece, world space.</summary>
        /// <param name="field">The field.</param>
        /// <param name="g">The piece.</param>
        /// <param name="inside">Whether it is smaller than the element that the piece is of (see <see cref="IsInside"/>).</param>
        internal Vector3 PlaceOf(RuptureField field, int g, bool inside)
        {
            Vector3 middle = transform.TransformPoint(pieces.centre[g]);
            if (!inside) return middle;
            int m = pieces.elementOf[g];
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            var piece = shape.pieces[g - e.firstPiece];
            Vector3 scale = Geometry.Abs(e.toStructure.lossyScale);
            if (!field.IsSmallerThan(Round(Vector3.Scale(piece.bounds.extents, scale)))) return middle;

            Vector3 at = middle, core = field.CoreAt(middle);
            for (int turn = 0; turn < Turns; turn++)
            {
                Vector3 local = Vector3.Scale(pieces.toShape[m].MultiplyPoint3x4(transform.InverseTransformPoint(core)), scale);
                at = transform.TransformPoint(e.toStructure.MultiplyPoint3x4(Unscaled(Closest(piece, shape, local, scale), scale)));
                Vector3 next = field.CoreAt(at);
                if ((next - core).sqrMagnitude < 1e-8f) break;
                core = next;
            }

            return at;
        }

        // (In the space of its shape, but as large as it stands in the building.)
        static Vector3 Closest(BakedPiece piece, BakedShape shape, Vector3 to, Vector3 scale)
        {
            if (piece.hull == HullKind.Convex && piece.hullCount > 3) return Geometry.ClosestOfHull(to, shape.hullPoints, piece.hullStart, piece.hullCount, scale);
            var box = piece.hull == HullKind.Box ? new Bounds(piece.boxCentre, piece.boxSize) : piece.bounds;
            return Geometry.Scaled(box, scale).ClosestPoint(to);
        }

        static Vector3 Unscaled(Vector3 p, Vector3 scale) => new(p.x / Mathf.Max(1e-6f, scale.x), p.y / Mathf.Max(1e-6f, scale.y), p.z / Mathf.Max(1e-6f, scale.z));

        // How far the corners of a box in the building are from its middle, m.
        float Round(Vector3 half) => half.magnitude * Mathf.Abs(transform.lossyScale.x);
    }
}
