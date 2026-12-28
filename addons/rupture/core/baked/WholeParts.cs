// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What would be crushed in a baked building that breaks from large to small, and has room to come out whole, does: a floor that
    /// lies flat drops flat, and on the outside a length of wall one room wide folds outwards, and breaks where it lands: into its
    /// walls and columns, and those into slabs. What stands upright inside has no room: it is crushed, and so what is above it keeps coming.
    /// </summary>
    sealed class WholeParts
    {
        const float Flat = 0.8f;            // m: as high as this at most, the way it is turned now
        const float AtTheSide = 0.7f;       // m from the outside of the part: it has nothing next to it there
        const float FoldsOut = 2.2f;        // m/s: how fast those go outwards
        const float TipsOver = 1.6f;        // rad/s: ...and turn over that way
        const float Level = 0.5f;           // the sine of the slope of a side that still counts as one

        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingBodies bodies;
        readonly PartShapes partShapes;
        readonly Connectivity connectivity;
        readonly PartGroups groups;
        readonly HashSet<int> seen = new();         // elements
        readonly HashSet<int> left = new();         // elements that came out whole
        readonly List<int> side = new();
        Vector3 outside;                            // the way out from that side, in the world
        bool? bearsFoot;                            // of what still stands, once asked for
        readonly Dictionary<int, Bounds> boxes = new();     // of the parts they come out of, by their numbers

        /// <summary>Initializes a new instance of the <see cref="WholeParts"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal WholeParts(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            bodies = building.bodies;
            partShapes = building.partShapes;
            connectivity = building.connectivity;
            groups = building.groups;
        }

        /// <summary>
        /// Takes out of `loose` what comes out whole. What was in pieces already, lay by itself, has no room or finds no body stays
        /// in it.
        /// </summary>
        /// <param name="loose">The pieces that would be crushed.</param>
        /// <param name="velocity">What they take over, m/s.</param>
        /// <param name="touched">The parts that lost something, by their numbers: they are added to it.</param>
        /// <returns>The mass of what came out, kg.</returns>
        internal float TakeOut(List<int> loose, Vector3 velocity, HashSet<int> touched)
        {
            if (!groups.InOrder) return 0f;
            seen.Clear();
            left.Clear();
            boxes.Clear();
            bearsFoot = null;
            float mass = 0f;
            foreach (int g in loose)
            {
                int m = pieces.elementOf[g];
                if (!seen.Add(m) || left.Contains(m) || !MayLeave(m)) continue;
                int from = pieces.elementState[m];
                side.Clear();
                if (LiesFlat(m, from)) side.Add(m);
                else if (IsOutside(m, from, out int axis, out float way)) FindSide(m, from, axis, way);
                else continue;
                Vector3 outwards = side.Count > 0 && !LiesFlat(m, from) ? outside : Vector3.zero;
                var body = connectivity.LeaveWhole(side);
                if (body == null) continue;
                foreach (int o in side) { left.Add(o); mass += structure.elements[o].mass; }
                if (from >= 0) touched.Add(from);
                body.rb.linearVelocity = velocity + outwards * FoldsOut;
                body.rb.angularVelocity = Vector3.Cross(Vector3.up, outwards) * TipsOver;
                if (from >= 0 && outwards != Vector3.zero) bodies.Spare(body, bodies.all[from].rb);
            }

            if (left.Count > 0) loose.RemoveAll(g => left.Contains(pieces.elementOf[g]));
            return mass;
        }

        // Whole still, of something larger than itself, no glass, and not in the ground. (Nor out of what stands while the rest may go
        // over it: that turns about what is crushed there bit by bit, and with whole walls gone it would drop straight down.)
        bool MayLeave(int m)
        {
            int on = pieces.elementState[m];
            if (on == ElementBroken || pieces.Shatters(m)) return false;
            if (on >= 0) return !bodies.all[on].IsLoneElement;
            if (bearsFoot ??= BearsFoot()) return false;
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] != Standing || pieces.grounded[g]) return false;
            return true;
        }

        // Whether what still stands is what the rest of the building turns about, or may yet: nothing large has left its foot so far.
        bool BearsFoot()
        {
            bool any = false;
            foreach (var body in bodies.all)
            {
                if (!body.active || body.radius <= building.crushAbove) continue;
                if (body.onFoot) return true;
                any = true;
            }

            return !any;
        }

        Transform PlaceOf(int from) => from >= 0 ? bodies.all[from].transform : transform;

        // Whether it does as it is turned now.
        bool LiesFlat(int m, int from) =>
            2f * Vector3.Dot(structure.elements[m].bounds.extents, Geometry.Abs(PlaceOf(from).InverseTransformDirection(Vector3.up))) <= Flat;

        // Whether it is on one of the upright sides of what it is part of: along which axis of that, and at which end of it.
        bool IsOutside(int m, int from, out int axis, out float way)
        {
            Vector3 up = PlaceOf(from).InverseTransformDirection(Vector3.up);
            float nearest = AtTheSide;
            axis = -1;
            way = 0f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(up[i]) > Level) continue;
                for (float end = -1f; end <= 1f; end += 2f)
                {
                    float far = FromSide(m, from, i, end);
                    if (far >= nearest) continue;
                    nearest = far;
                    axis = i;
                    way = end;
                }
            }
            if (axis < 0) return false;
            outside = Vector3.zero;
            outside[axis] = way;
            outside = PlaceOf(from).TransformDirection(outside);
            outside.y = 0f;
            outside.Normalize();
            return true;
        }

        // How far an element is from a side of what it is part of, m.
        float FromSide(int m, int from, int axis, float way)
        {
            if (!boxes.TryGetValue(from, out var all)) boxes[from] = all = from >= 0 ? partShapes.BoxOf(bodies.all[from]) : structure.bounds;
            var box = structure.elements[m].bounds;
            return way > 0f ? all.max[axis] - box.max[axis] : box.min[axis] - all.min[axis];
        }

        // All of the room it is of that is on that side too: a length of outside wall with its columns, in one.
        void FindSide(int m, int from, int axis, float way)
        {
            foreach (int o in groups.InRoomOf(m))
                if (pieces.elementState[o] == from && !left.Contains(o) && MayLeave(o) && !LiesFlat(o, from) && FromSide(o, from, axis, way) < AtTheSide) side.Add(o);
        }
    }
}
