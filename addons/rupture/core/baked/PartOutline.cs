// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// Which heights of the building a loose part fills, and what only hangs under those or stands up above them. A box round all of
    /// it would reach as far down as the last scrap of a wall, over the whole width of a storey, and hold that up in the air.
    /// </summary>
    sealed class PartOutline
    {
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        const float Slice = 0.25f;              // m
        const float Edge = 1e-3f;               // of a slice: what reaches no further into one is not in it
        const float Fills = 0.5f;               // of what the building had there, over as much ground as the part covers
        const float SticksOut = 0.15f;          // m, past what is filled: less is as good as inside
        float foot;
        float[] whole, has;                     // kg in each slice: as built, and of the part last looked at
        Rect[] ground;                          // what the building covers in each
        /// <summary>From where to where the part last looked at is filled, m, in the building's own space.</summary>
        internal float low, high;

        /// <summary>Initializes a new instance of the <see cref="PartOutline"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal PartOutline(BakedBuilding building)
        {
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Finds between which heights a part is filled, into <see cref="low"/> and <see cref="high"/>.</summary>
        /// <param name="body">The part.</param>
        /// <param name="all">Take it as filled from top to bottom.</param>
        internal void Look(BakedBody body, bool all)
        {
            if (all) { low = float.MinValue; high = float.MaxValue; return; }
            if (whole == null) Build();
            System.Array.Clear(has, 0, has.Length);
            Vector3 least = Vector3.positiveInfinity, most = Vector3.negativeInfinity;
            void Take(Bounds box, float mass) { Spread(has, box, mass); least = Vector3.Min(least, box.min); most = Vector3.Max(most, box.max); }
            foreach (int m in body.elements) Take(structure.elements[m].bounds, structure.elements[m].mass);
            foreach (int g in body.pieces) Take(BoxOf(g), pieces.mass[g]);
            float covers = (most.x - least.x) * (most.z - least.z);
            int first = -1, last = -1;
            for (int k = 0; k < has.Length; k++)
            {
                float share = Mathf.Min(1f, covers / Mathf.Max(0.01f, ground[k].width * ground[k].height));
                if (has[k] <= 0f || has[k] < whole[k] * share * Fills) continue;
                if (first < 0) first = k;
                last = k;
            }

            // (Filled nowhere: a few scraps far apart.)
            low = first < 0 ? float.MaxValue : Mathf.Max(least.y, foot + first * Slice);
            high = first < 0 ? float.MinValue : Mathf.Min(most.y, foot + (last + 1) * Slice);
        }

        /// <summary>Whether something of the part reaches past where it is filled, so that it collides by itself.</summary>
        internal bool Sticks(Bounds box) => box.min.y < low - SticksOut || box.max.y > high + SticksOut;

        /// <summary>What of it lies where the part is filled. False: nothing.</summary>
        internal bool Within(ref Bounds box)
        {
            Vector3 min = box.min, max = box.max;
            min.y = Mathf.Max(min.y, low); max.y = Mathf.Min(max.y, high);
            if (max.y <= min.y) return false;
            box.SetMinMax(min, max);
            return true;
        }

        /// <summary>The box round a piece, in the building's own space.</summary>
        internal Bounds BoxOf(int g)
        {
            var e = structure.elements[pieces.elementOf[g]];
            return Geometry.Across(structure.shapes[e.shape].pieces[g - e.firstPiece].bounds, e.toStructure);
        }

        void Build()
        {
            foot = structure.bounds.min.y;
            int slices = Mathf.Max(1, Mathf.CeilToInt(structure.bounds.size.y / Slice));
            whole = new float[slices]; has = new float[slices]; ground = new Rect[slices];
            foreach (var e in structure.elements)
            {
                Spread(whole, e.bounds, e.mass);
                var (from, to) = SlicesOf(e.bounds);
                var below = Rect.MinMaxRect(e.bounds.min.x, e.bounds.min.z, e.bounds.max.x, e.bounds.max.z);
                for (int k = from; k <= to; k++) ground[k] = ground[k].width <= 0f ? below : Around(ground[k], below);
            }
        }

        static Rect Around(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        (int from, int to) SlicesOf(Bounds box)
        {
            int last = whole.Length - 1;
            int from = Mathf.Clamp(Mathf.FloorToInt((box.min.y - foot) / Slice + Edge), 0, last);
            return (from, Mathf.Clamp(Mathf.CeilToInt((box.max.y - foot) / Slice - Edge) - 1, from, last));
        }

        // Its mass over the slices it is in, by how much of it is in each.
        void Spread(float[] into, Bounds box, float mass)
        {
            var (from, to) = SlicesOf(box);
            if (from == to) { into[from] += mass; return; }
            for (int k = from; k <= to; k++)
            {
                float inside = Mathf.Min(box.max.y, foot + (k + 1) * Slice) - Mathf.Max(box.min.y, foot + k * Slice);
                into[k] += mass * Mathf.Max(0f, inside) / box.size.y;
            }
        }
    }
}
