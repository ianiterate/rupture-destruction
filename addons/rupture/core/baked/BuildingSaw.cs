// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// Saws through a baked building: a blade leaves a slot as wide as its kerf. A piece in its way keeps what lies on one side of the
    /// slot, and what lies on the other goes with a neighbour there. What nothing holds any more then falls, as after any other break.
    /// </summary>
    sealed class BuildingSaw
    {
        const float Narrowest = 0.03f, Least = 0.05f, Hair = 1e-3f;       // m: the slot; what would be thinner than that goes with it

        readonly BakedBuilding building;
        readonly BuildingPieces pieces;
        readonly BuildingLinks links;
        readonly BuildingSections sections;
        readonly BuildingBodies bodies;
        readonly BuildingDebris debris;
        readonly Connectivity connectivity;
        readonly SawnPieces sawn;

        readonly Dictionary<int, BladeSlot> slots = new();             // where a blade last cut a piece
        readonly HashSet<int> loosened = new();             // the loose parts that were cut now
        readonly List<int> todo = new();

        /// <summary>Initializes a new instance of the <see cref="BuildingSaw"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingSaw(BakedBuilding building)
        {
            this.building = building;
            pieces = building.pieces;
            links = building.links;
            sections = building.sections;
            bodies = building.bodies;
            debris = building.debris;
            connectivity = building.connectivity;
            sawn = building.sawn;
        }

        /// <summary>Cuts through what of some pieces a blade has come to the middle of.</summary>
        /// <param name="touched">The pieces it is in. Those that are not sawn but break whole (glass) are left in the list.</param>
        /// <param name="cut">The blade.</param>
        /// <returns>What it took out, kg. 0: it cut nothing.</returns>
        internal float Cut(List<int> touched, in BladeCut cut)
        {
            todo.Clear(); loosened.Clear();
            float lost = 0f;
            for (int i = touched.Count - 1; i >= 0; i--)
            {
                int g = touched[i];
                if (pieces.Shatters(pieces.elementOf[g])) continue;
                touched.RemoveAt(i);
                if (!slots.TryGetValue(g, out var slot) || !slot.Holds(cut)) todo.Add(g);
            }

            int count = 0;
            foreach (int g in todo)
            {
                float mass = CutThrough(g, cut);
                if (mass <= 0f) continue;
                lost += mass;
                count++;
            }

            foreach (int id in loosened) connectivity.Resplit(bodies.all[id]);
            if (count == 0) return 0f;
            pieces.changes++;
            debris.Crunch(cut.Point, Vector3.down, pieces.elementOf[todo[0]], Mathf.Min(6, 2 * count), lost);
            building.TellBroke(count, cut.Point);
            return lost;
        }

        float CutThrough(int g, in BladeCut cut)
        {
            int ride = pieces.state[g];
            if (ride == Gone) return 0f;
            var on = ride >= 0 ? bodies.all[ride].transform : building.transform;
            var plane = new Plane(on.InverseTransformDirection(cut.Plane.normal), on.InverseTransformPoint(cut.Centre));
            if (!sawn.TryBits(g, out var bits)) { Open(g); return 0f; }        // (what is bent has a mesh for its pieces once it was drawn in pieces)
            List<SawnBit> before = new(), behind = new();
            if (!Part(bits, plane, cut, on, before, behind)) return 0f;
            Open(g);
            float mass = pieces.mass[g];
            var kept = behind.Count == 0 || (before.Count > 0 && Keeps(g, before, behind)) ? before : behind;
            var other = kept == before ? behind : before;
            int neighbour = other.Count == 0 ? -1 : Neighbour(g, other, plane, other == before);
            if (neighbour < 0 && other.Count > 0 && !pieces.grounded[g])
            {
                int instead = Neighbour(g, kept, plane, kept == before);
                if (instead >= 0) (kept, other, neighbour) = (other, kept, instead);
            }

            float whole = VolumeOf(bits), share = VolumeOf(kept) / Mathf.Max(1e-9f, whole);
            foreach (var bit in before) mass -= sawn.MassOf(bit);
            foreach (var bit in behind) mass -= sawn.MassOf(bit);
            Put(g, kept, cut);
            if (neighbour >= 0 && sawn.TryBits(neighbour, out var more))
            {
                Open(neighbour);
                more.AddRange(other);
                Put(neighbour, more, cut);
            }
            else foreach (var bit in other) debris.Crumbles(bit, ride, sawn.MassOf(bit));

            LetGo(g, kept, share);
            if (ride >= 0) { bodies.Unfreeze(bodies.all[ride]); loosened.Add(ride); }
            else pieces.supportDirty = true;
            return Mathf.Max(mass, 1e-3f);
        }

        // Cuts those bits that the blade has come to the middle of. False: it leaves all of them as they were.
        bool Part(List<SawnBit> bits, Plane plane, in BladeCut cut, Transform on, List<SawnBit> before, List<SawnBit> behind)
        {
            float half = 0.5f * Mathf.Max(Narrowest, 2f * Mathf.Min(cut.HalfExtents.x, cut.HalfExtents.y, cut.HalfExtents.z)), least = Least + half;
            bool changed = false;
            foreach (var bit in bits)
            {
                var (far, back) = bit.Reach(plane);
                bool inSlot = Mathf.Min(far, back) > Hair - half && Covers(cut, on.TransformPoint(plane.ClosestPointOnPlane(bit.centre)));
                if (inSlot && far > least && back > least && bit.Cut(plane, 2f * half, InsideOf(bit), out var top, out var bottom))
                {
                    before.Add(top);
                    behind.Add(bottom);
                    changed = true;
                    continue;
                }

                // Along its edge the slot takes that off: two pieces that met there do not touch any more.
                bool over = far > back;
                var edge = over ? new Plane(plane.normal, plane.distance - half) : new Plane(-plane.normal, -plane.distance - half);
                bool along = inSlot && Mathf.Min(far, back) <= least && Mathf.Max(far, back) > least;
                var trimmed = along ? bit.Trimmed(edge, InsideOf(bit)) : null;
                (over ? before : behind).Add(trimmed ?? bit);
                changed |= trimmed != null;
            }

            return changed;
        }

        int InsideOf(SawnBit bit)
        {
            var shape = building.structure.shapes[building.structure.elements[bit.element].shape];
            return building.structure.materials[shape.inside] ? shape.inside : shape.surface;
        }

        static bool Covers(in BladeCut cut, Vector3 at)
        {
            Vector3 off = Geometry.Abs(Quaternion.Inverse(cut.Rotation) * (at - cut.Centre)), half = cut.HalfExtents;
            return off.x <= half.x + Least && off.y <= half.y + Least && off.z <= half.z + Least;
        }

        // Whether the piece itself is what lies before the slot from now on: on the ground its foot, else the larger half.
        bool Keeps(int g, List<SawnBit> before, List<SawnBit> behind) =>
            pieces.grounded[g] ? LowestOf(before) < LowestOf(behind) : VolumeOf(before) >= VolumeOf(behind);

        static float LowestOf(List<SawnBit> bits)
        {
            float low = float.MaxValue;
            foreach (var bit in bits) low = Mathf.Min(low, bit.bounds.min.y);
            return low;
        }

        static float VolumeOf(List<SawnBit> bits)
        {
            float volume = 0f;
            foreach (var bit in bits) volume += bit.volume;
            return volume;
        }

        // What goes with a piece's neighbour: the one it holds on to best, rather of the same wall and on its own side of the slot. -1: it hangs on none.
        int Neighbour(int g, List<SawnBit> bits, Plane plane, bool before)
        {
            int best = -1;
            float most = 0f;
            for (int i = links.start[g]; i < links.start[g + 1]; i++)
            {
                int o = links.other[i], m = pieces.elementOf[o];
                if (pieces.state[o] != pieces.state[g] || links.broken[links.id[i]] || pieces.Shatters(m)) continue;
                float holds = links.area[links.id[i]] * (m == pieces.elementOf[g] ? 3f : 1f) * (plane.GetSide(pieces.centre[o]) == before ? 3f : 1f);
                if (holds <= most || !sawn.Touch(bits, o) || !sawn.TryBits(o, out _)) continue;
                (best, most) = (o, holds);
            }

            return best;
        }

        // Its element is in pieces from now on.
        void Open(int g)
        {
            int m = pieces.elementOf[g];
            if (!pieces.InPieces(m)) connectivity.BreakElement(m);
        }

        void Put(int g, List<SawnBit> bits, in BladeCut cut)
        {
            sawn.Put(g, bits);
            if (pieces.state[g] == Standing) sections.Collide(g, bits);
            var on = pieces.state[g] >= 0 ? bodies.all[pieces.state[g]].transform : building.transform;
            slots[g] = new BladeSlot(cut.Blade, cut.Plane, cut.Plane.ClosestPointOnPlane(on.TransformPoint(pieces.centre[g])));
        }

        // It holds on only to what still touches it, and by less.
        void LetGo(int g, List<SawnBit> bits, float share)
        {
            for (int i = links.start[g]; i < links.start[g + 1]; i++)
            {
                int joint = links.id[i];
                if (links.broken[joint]) continue;
                if (!sawn.Touch(bits, links.other[i])) links.broken[joint] = true;
                links.area[joint] *= share;
                links.crush[joint] *= share;
            }
        }

        /// <summary>No blade was ever here.</summary>
        internal void Forget() => slots.Clear();
    }
}
