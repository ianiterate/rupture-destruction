// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>Which pieces of a baked building are within reach of a blow, a blast or a beam, and what each costs to break.</summary>
    sealed class PieceReach
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;
        readonly PieceStrength strength;
        readonly BuildingBodies bodies;

        /// <summary>The pieces within reach, as last looked for.</summary>
        internal readonly List<int> all = new();
        /// <summary>The same, to see whether one is among them already.</summary>
        readonly HashSet<int> known = new();
        readonly List<int> rest = new();        // of a level, while it is looked at

        /// <summary>Initializes a new instance of the <see cref="PieceReach"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PieceReach(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
            strength = building.strength;
            bodies = building.bodies;
        }

        /// <summary>The pieces, standing or falling, within a radius of a world point.</summary>
        internal void Round(Vector3 point, float radius)
        {
            using var perf = RupturePerf.Measure("Baked.Reach");
            all.Clear();
            var s = structure;
            Vector3 local = transform.InverseTransformPoint(point);
            float r2 = radius * radius;
            foreach (var b in bodies.all) b.near = b.active && (b.rb.worldCenterOfMass - point).sqrMagnitude < (radius + b.radius) * (radius + b.radius);
            for (int m = 0; m < s.elements.Length; m++)
            {
                int state = pieces.elementState[m];
                if (state == ElementStanding && s.elements[m].bounds.SqrDistance(local) > r2) continue;
                if (state < 0 || bodies.all[state].near) ReachPieces(m, point, local, r2);
            }

            if (pieces.HasSmaller) ReachSmaller(point, r2);
        }

        /// <summary>
        /// Leaves out the pieces that are loose by themselves: a blow has nothing left to break there, it only pushes them. (Where rubble
        /// breaks again, those that break and that its energy, J, pays for are kept.)
        /// </summary>
        internal void DropLoose(float energy = float.PositiveInfinity)
        {
            int kept = 0;
            for (int i = 0; i < all.Count; i++)
            {
                int body = pieces.state[all[i]];
                if (body < 0 || building.partShapes.CanBreak(bodies.all[body]) || BreaksAgain(all[i], bodies.all[body], ref energy)) all[kept++] = all[i];
            }

            all.RemoveRange(kept, all.Count - kept);
        }

        bool BreaksAgain(int g, BakedBody body, ref float energy)
        {
            if (!building.partShapes.CanBreakAgain(body)) return false;
            float price = PriceOf(pieces.mass[g], g);
            if (price > energy) return false;
            energy -= price;
            return true;
        }

        // The smaller pieces that loose ones have broken into: each lies by itself.
        void ReachSmaller(Vector3 point, float r2, int within = -1)
        {
            foreach (var body in bodies.all)
            {
                if (!body.near || body.pieces.Count != 1) continue;
                int g = PartShapes.Only(body.pieces), m = pieces.elementOf[g];
                if (!pieces.IsSmaller(g) || (within >= 0 && m != within)) continue;
                if (pieces.BoundsOf(g).SqrDistance(pieces.toShape[m].MultiplyPoint3x4(body.transform.InverseTransformPoint(point))) <= r2) all.Add(g);
            }
        }

        // (Pieces may ride bodies: each is looked for where it is. local: the same point as the building stands.)
        void ReachPieces(int m, Vector3 point, Vector3 local, float r2)
        {
            var e = structure.elements[m];
            var baked = structure.shapes[e.shape].pieces;
            Matrix4x4 shapeFrame = pieces.toShape[m];
            for (int k = 0; k < baked.Length; k++)
            {
                int g = e.firstPiece + k, body = pieces.state[g];
                if (body == Gone || (body >= 0 && !bodies.all[body].near)) continue;
                Vector3 inStructure = body >= 0 ? bodies.all[body].transform.InverseTransformPoint(point) : local;
                if (baked[k].bounds.SqrDistance(shapeFrame.MultiplyPoint3x4(inStructure)) <= r2) all.Add(g);
            }
        }

        /// <summary>Every piece the beam passes through, standing or riding a loose part, into `all`.</summary>
        internal void Along(in Fan fan)
        {
            all.Clear();
            var here = fan.In(transform);
            bool near = pieces.StandingCount > 0 && here.Touches(structure.bounds);
            foreach (var b in bodies.all) b.near = b.active && fan.Touches(new Bounds(b.rb.worldCenterOfMass, Vector3.one * (2f * b.radius)));
            for (int m = 0; m < pieces.elementState.Length; m++)
            {
                int on = pieces.elementState[m];
                if (on < 0 && near) ReachIn(m, Standing, here);
                else if (on >= 0 && bodies.all[on].near) ReachIn(m, on, fan.In(bodies.all[on].transform));
            }

            // (Single pieces that ride a body are listed on it: far fewer than all the broken elements' pieces.)
            foreach (var b in bodies.all) if (b.near && b.pieces.Count > 0) ReachRiding(b, fan.In(b.transform));
        }

        void ReachRiding(BakedBody body, in Fan fan)
        {
            foreach (int g in body.pieces)
                if (pieces.state[g] == body.id && fan.Touches(pieces.BoundsOf(g), structure.elements[pieces.elementOf[g]].toStructure)) all.Add(g);
        }

        // The pieces of an element that the beam passes through: those that stand, or ride one body.
        void ReachIn(int m, int whose, in Fan fan)
        {
            var e = structure.elements[m];
            if (!fan.Touches(e.bounds)) return;
            var baked = structure.shapes[e.shape].pieces;
            for (int k = 0; k < baked.Length; k++)
                if (pieces.state[e.firstPiece + k] == whose && fan.Touches(baked[k].bounds, e.toStructure)) all.Add(e.firstPiece + k);
        }

        /// <summary>Everything of a part below a height (measured along its own direction that points up now), into `all`.</summary>
        internal void Underside(BakedBody body, Vector3 up, float height)
        {
            known.Clear();
            foreach (int g in all) known.Add(g);
            foreach (int m in body.elements)
            {
                if (Vector3.Dot(structure.elements[m].bounds.center, up) > height) continue;
                var (first, end) = structure.PiecesOf(m);
                for (int g = first; g < end; g++) if (known.Add(g)) all.Add(g);
            }
            foreach (int g in body.pieces) if (Vector3.Dot(pieces.centre[g], up) <= height && known.Add(g)) all.Add(g);
        }

        /// <summary>Adds the rest of every level of a part that is in `all` for the most of it: it goes as a whole, and leaves no column of its own standing under the next.</summary>
        internal void WholeLevels(BakedBody body)
        {
            var levels = building.levels.of;
            var taken = new Dictionary<int, int>();
            known.Clear();
            foreach (int g in all) { known.Add(g); taken[levels[g]] = taken.GetValueOrDefault(levels[g]) + 1; }
            foreach (var (level, count) in taken)
            {
                rest.Clear();
                foreach (int g in body.pieces) if (levels[g] == level && known.Add(g)) rest.Add(g);
                foreach (int m in body.elements)
                {
                    var (first, end) = structure.PiecesOf(m);
                    for (int g = first; g < end; g++) if (levels[g] == level && known.Add(g)) rest.Add(g);
                }

                if (rest.Count < count) all.AddRange(rest);
            }
        }

        /// <summary>The piece at a point on the surface, or -1: one that is loose by itself does not count.</summary>
        /// <param name="point">The point, in the world.</param>
        /// <param name="within">How far off it may be, m.</param>
        internal int At(Vector3 point, float within)
        {
            Round(point, within);
            DropLoose();
            int nearest = -1;
            float best = float.PositiveInfinity;
            foreach (int g in all)
            {
                int body = pieces.state[g];
                Vector3 at = pieces.toShape[pieces.elementOf[g]].MultiplyPoint3x4((body >= 0 ? bodies.all[body].transform : transform).InverseTransformPoint(point));
                // (Pieces are cut at any angle, so their boxes overlap: of those the point lies in, the one whose middle is nearest.)
                var box = pieces.BoundsOf(g);
                float far = (box.SqrDistance(at) * 1e4f) + (box.center - at).sqrMagnitude;
                if (far >= best) continue;
                best = far;
                nearest = g;
            }

            return nearest;
        }

        /// <summary>The pieces within a radius of a point that are of the same element as one of them, into `all`.</summary>
        internal void OfOneElement(int piece, Vector3 point, float radius)
        {
            all.Clear();
            int m = pieces.elementOf[piece];
            foreach (var b in bodies.all) b.near = b.active;
            ReachPieces(m, point, transform.InverseTransformPoint(point), radius * radius);
            if (pieces.HasSmaller) ReachSmaller(point, radius * radius, m);
            DropLoose();
        }

        /// <summary>
        /// What a blow can pay for of all it reaches, the nearest first: a light part, or a slow one, only chips a sound building.
        /// </summary>
        /// <param name="point">Where it lands, in the world.</param>
        /// <param name="energy">What it has, J.</param>
        /// <param name="cost">How many times over it pays: as much as a vehicle that rams it (see BuildingStrikes), or just once.</param>
        /// <param name="first">The piece that is paid for before all others. -1: the nearest.</param>
        internal void KeepAffordable(Vector3 point, float energy, float cost, int first = -1)
        {
            Vector3 at = transform.InverseTransformPoint(point);
            all.Sort((x, y) =>
            {
                if (x != y && (x == first || y == first)) return x == first ? -1 : 1;
                int nearer = (pieces.centre[x] - at).sqrMagnitude.CompareTo((pieces.centre[y] - at).sqrMagnitude);
                return nearer != 0 ? nearer : x.CompareTo(y);
            });
            for (int i = 0; i < all.Count; i++)
            {
                energy -= PriceOf(pieces.mass[all[i]], all[i]) * cost;
                if (energy >= 0f) continue;
                all.RemoveRange(i, all.Count - i);
                return;
            }
        }

        /// <summary>What it cost to break out what was reached, J, each piece at the price of its own material: a wall of brick with a timber window in it is not all timber.</summary>
        /// <param name="freed">How much of it came loose, kg.</param>
        internal float PriceOfAll(float freed)
        {
            float mass = 0f, price = 0f;
            foreach (int g in all)
            {
                mass += pieces.mass[g];
                price += PriceOf(pieces.mass[g], g);
            }

            return mass > 0f ? price * (freed / mass) : 0f;
        }

        /// <summary>What it costs a bullet to make its own way through a piece, J: it crushes what is before it to powder.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="radius">Of the bullet, m.</param>
        internal float ToBore(int piece, float radius)
        {
            Vector3 size = pieces.BoundsOf(piece).size;
            return Mathf.PI * radius * radius * Mathf.Min(size.x, size.y, size.z) * pieces.MatterOf(pieces.elementOf[piece]).crushEnergy * strength.Of(piece);
        }

        /// <summary>The energy it takes to break that much mass out, J: its volume times what the material of one of its pieces takes to shatter.</summary>
        internal float PriceOf(float mass, int piece)
        {
            var physical = pieces.MatterOf(pieces.elementOf[piece]);
            return mass / Mathf.Max(1f, physical.density) * physical.shatterEnergy * strength.Of(piece) * building.strikeEnergyCost;
        }
    }
}
