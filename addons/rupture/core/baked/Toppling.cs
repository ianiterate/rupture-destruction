// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>A baked building, or the top of one, that goes over like a felled tree: whether it does, which way, and what gives way at its foot.</summary>
    sealed class Toppling
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingLevels levels;
        readonly BuildingDebris debris;
        readonly Connectivity connectivity;
        readonly PieceBreaker breaker;
        readonly PartStrains strains;
        readonly BuildingPushes pushes;
        readonly Footing footing;
        readonly GivingWay givingWay;

        const float GetsOver = 1.25f;           // more than just enough to rise over the edge: it would hang there
        const float SlowestOver = 0.04f, FastestOver = 1f;   // rad/s
        const float TurnsFor = 4f;              // s, that it takes at most to go over
        const float InLine = 0.5f;              // m
        Vector3 tippedWay;                      // which way it went over last (in the building's own space), or zero
        float tippedUntil;
        readonly HashSet<int> farElements = new();   // the columns and walls on the far side
        readonly List<int> farSide = new();     // their pieces, to be crushed

        /// <summary>Initializes a new instance of the <see cref="Toppling"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal Toppling(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            links = building.links;
            levels = building.levels;
            debris = building.debris;
            connectivity = building.connectivity;
            breaker = building.breaker;
            strains = building.strains;
            pushes = building.pushes;
            footing = building.footing;
            givingWay = building.givingWay;
        }

        /// <summary>It has not gone over.</summary>
        internal void Forget() => tippedWay = Vector3.zero;

        /// <summary>
        /// It goes like a tree that is felled: what stands on the far side of that storey is crushed under all that has come onto
        /// it, and what is above turns over what is left on the near side, as fast as the blow turns it.
        /// </summary>
        internal void TipOver(int level, Vector2 lean, float height)
        {
            Vector3 way = new Vector3(lean.x, 0f, lean.y).normalized;
            float mass = 0f; Vector3 middle = Vector3.zero;
            for (int g = 0; g < pieces.state.Length; g++)
                if (pieces.state[g] == Standing && levels.of[g] >= level) { mass += pieces.mass[g]; middle += pieces.centre[g] * pieces.mass[g]; }
            mass = Mathf.Max(1f, mass);
            middle /= mass;
            float up = middle.y - height, back = Notch(level, way, Vector3.Dot(middle, way)) - Vector3.Dot(middle, way), arm = Mathf.Sqrt(up * up + back * back);
            // (How hard it is to turn about that edge, for a kg: as a solid block.)
            float inertia = arm * arm * 4f / 3f;
            float turns = Vector2.Dot(pushes.TurnedOver(height), new Vector2(way.x, way.z)) * BakedBuilding.Pull * building.BlowTime - pushes.GiveBack(mass, height, way);
            // (With nothing crushed it first has to rise over that edge.)
            float least = back > 0f ? Mathf.Sqrt(2f * BakedBuilding.Pull * (arm - up) / inertia) * GetsOver : SlowestOver;
            connectivity.pendingLean = transform.TransformDirection(way) * Mathf.Clamp(turns / (mass * inertia), least, FastestOver);
            connectivity.pendingLeanHeight = levels.HeightInWorld(height);
            connectivity.pendingArm = transform.TransformDirection(Vector3.up * up - way * back);
            tippedWay = way;
            tippedUntil = building.Clock + TurnsFor;
            strains.overloaded.Clear();
            if (farSide.Count == 0) return;
            breaker.Loosen(farSide, transform.TransformPoint(pieces.MiddleOf(farSide)), Loosening.Overloaded, Vector3.down, building.crunch);
        }

        /// <summary>
        /// A push has broken a column or a wall on the far side. When what is left of that storey cannot keep up what stands on it,
        /// all that carries too much goes at once: bursting one by one they would turn the building off to one side.
        /// </summary>
        internal bool GoesOver(int broken)
        {
            if (pieces.flat[pieces.elementOf[broken]] || givingWay.StoreyGoing) return false;
            var box = structure.elements[pieces.elementOf[broken]].bounds;
            int level = Mathf.Clamp(Mathf.CeilToInt((box.min.y - levels.foot) / building.levelHeight), 1, levels.across.Length - 1);
            float height = levels.foot + level * building.levelHeight, above = WeighAbove(level, out var moment);
            Vector2 over = pushes.TurnedOver(height);
            if (above <= 0f || over == Vector2.zero) return false;
            footing.FindUnburdened(level);
            if (footing.supports.Count > 0 && footing.Over((moment + over) / above, building.tippingMargin)) return false;
            TipOver(level, over, height);
            pieces.supportDirty = true;
            return true;
        }

        // What stands on a level and has landed there, kg, and its moment about the middle of the building.
        float WeighAbove(int level, out Vector2 moment)
        {
            float above = 0f;
            moment = Vector2.zero;
            for (int g = 0; g < pieces.state.Length; g++)
            {
                if (pieces.state[g] != Standing || levels.of[g] < level) continue;
                above += pieces.mass[g];
                moment += new Vector2(pieces.centre[g].x, pieces.centre[g].z) * pieces.mass[g];
            }

            foreach (var (on, weight, at) in pushes.landed) if (on >= level) { above += weight; moment += at * weight; }
            return above;
        }

        /// <summary>Whether a column or a wall is one of those that what is going over turns about.</summary>
        internal bool TurnsOver(int first) => tippedWay != Vector3.zero && building.Clock < tippedUntil && !pieces.flat[pieces.elementOf[first]];

        /// <summary>
        /// It gives way under all that weight, and those in line with it at once: one after another they would turn what goes over
        /// aside, past what it falls towards.
        /// </summary>
        internal void WithItsRow(int first)
        {
            var box = structure.elements[pieces.elementOf[first]].bounds;
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                if (pieces.flat[m] || (pieces.elementState[m] != ElementStanding && pieces.elementState[m] != ElementBroken)) continue;
                var other = structure.elements[m].bounds;
                if (Mathf.Abs(Vector3.Dot(other.center - box.center, tippedWay)) > InLine || other.min.y > box.center.y || other.max.y < box.center.y) continue;
                breaker.Overcome(m);
            }
        }

        // Cuts a storey through, and finds what stands on the far side of it, to be crushed (farSide). Returns how far
        // what is left reaches that way.
        float Notch(int level, Vector3 way, float middle)
        {
            farSide.Clear(); farElements.Clear();
            float edge = float.MinValue, furthest = float.MinValue;
            foreach (int i in levels.across[level])
            {
                if (!connectivity.CutJoint(i)) continue;
                int a = pieces.elementOf[links.a[i]], b = pieces.elementOf[links.b[i]];
                debris.Crunch(transform.TransformPoint(links.point[i]), Vector3.zero, a, 2, 0f);
                float reaches = Mathf.Min(Reaches(links.a[i], way), Reaches(links.b[i], way));
                furthest = Mathf.Max(furthest, reaches);
                bool farA = OnFarSide(a, way, middle), farB = OnFarSide(b, way, middle);
                if (farA) farElements.Add(a);
                if (farB) farElements.Add(b);
                if (!farA && !farB) edge = Mathf.Max(edge, reaches);
            }
            // (Nothing on the near side to turn over: then it goes over the far side itself.)
            if (edge <= float.MinValue) return furthest;
            foreach (int m in farElements) TakeStanding(m, farSide);
            return edge;
        }

        // The pieces of an element that still stand, without those on the ground.
        void TakeStanding(int m, List<int> into)
        {
            var (first, end) = structure.PiecesOf(m);
            for (int g = first; g < end; g++) if (pieces.state[g] == Standing && !pieces.grounded[g]) into.Add(g);
        }

        // A column or a wall (no floor) that stands well past the middle.
        bool OnFarSide(int m, Vector3 way, float middle)
        {
            var box = structure.elements[m].bounds;
            return !BuildingPieces.LiesFlat(box) && Vector3.Dot(box.center, way) > middle + 0.5f;
        }

        // How far a piece reaches one way, level.
        float Reaches(int g, Vector3 way)
        {
            var e = structure.elements[pieces.elementOf[g]];
            var box = Geometry.Across(structure.shapes[e.shape].pieces[g - e.firstPiece].bounds, e.toStructure);
            return Vector3.Dot(box.center, way) + Mathf.Abs(way.x) * box.extents.x + Mathf.Abs(way.z) * box.extents.z;
        }
    }
}
