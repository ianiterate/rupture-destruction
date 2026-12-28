// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>One place in the field from which the skin of a liquid is made.</summary>
    struct PoolPlace
    {
        public Vector3 middle, marks;        // of the drops round it, by how near they are; and of the pattern on them
        public float weight, size, heat;
        public int point;                    // of the skin, in the box that begins here
    }

    /// <summary>
    /// The skin over the drops that have melted: a mesh round all of them, smooth where they lie close, and down into the floor
    /// where they lie on it. The field is that of Zhu and Bridson (2005), the mesh a surface net; only places near a drop are
    /// worked out, in blocks of eight a side.
    /// </summary>
    [BurstCompile]
    struct PoolJob : IJob
    {
        internal const int Side = 8, InBlock = Side * Side * Side;
        internal const int Results = 4, Points = 0, Corners = 1, Blocks = 2;
        const int MostBlocksWide = 96;
        const float Finer = 0.5f;            // of the drops' spacing: a place in the field
        const float Feels = 1.9f, Thick = 0.72f;     // spacings: how far a drop is felt, and how thick it is drawn
        const float Dome = 0.62f;            // spacings: how high one is that lies on the floor by itself
        const float Under = 0.85f;           // of that: what is still solid under the melt

        [ReadOnly] public NativeArray<byte> state, bare, floors;
        [ReadOnly] public NativeArray<Vector3> shown, marks, floorAt, floorUp;
        [ReadOnly] public NativeArray<float> mass, heat, rim;
        public NativeArray<int> blocks;      // per block of the box round it all, where its places are, or -1
        public NativeArray<PoolPlace> places;
        public NativeArray<Vector3Int> where;        // per block that is in use
        public NativeArray<Vector3> outAt, outNormal, outBox;
        public NativeArray<Vector4> outHeat;
        public NativeArray<int> outCorners, results;
        public float spacing;

        Vector3 low;
        Vector3Int wide;
        float grid;
        int used, points, corners;

        public void Execute()
        {
            results[Points] = results[Corners] = results[Blocks] = 0;
            used = points = corners = 0;
            if (!FindBox()) return;
            for (int i = 0; i < state.Length; i++) if (Counts(i)) Spread(i);
            results[Blocks] = used;
            if (used > where.Length) return;     // (more room is made for the next time)
            for (int b = 0; b < used; b++) PlacePoints(b);
            if (points > outAt.Length) { results[Points] = points; return; }
            for (int b = 0; b < used; b++) PlaceCorners(b);
            results[Points] = points; results[Corners] = corners;
        }

        // (The melt also covers what is still solid where it has been eaten, or one would look into an empty shell.)
        bool Counts(int i) => state[i] == MeltJob.Solid ? bare[i] != 0 : state[i] != MeltJob.Gone;

        bool FindBox()
        {
            low = Vector3.zero;
            Vector3 from = Vector3.positiveInfinity, to = Vector3.negativeInfinity, thick = Vector3.one * (spacing * Thick), lowest = from;
            for (int i = 0; i < state.Length; i++)
            {
                if (!Counts(i)) continue;
                from = Vector3.Min(from, shown[i]); to = Vector3.Max(to, shown[i]);
                Vector3 under = shown[i] - thick;
                // (The skin goes on into the floor, but it does not lie lower than that.)
                if (floors[i] != 0 && under.y < floorAt[i].y && shown[i].y > floorAt[i].y) under.y = floorAt[i].y;
                lowest = Vector3.Min(lowest, under);
            }
            if (from.x > to.x) return false;
            outBox[0] = lowest; outBox[1] = to + thick;
            grid = spacing * Finer;
            Vector3 margin = Vector3.one * (spacing * (Feels + 1.5f));
            from -= margin; to += margin;
            // (Drops that went very far apart are drawn more coarsely.)
            grid = Mathf.Max(grid, Mathf.Max(to.x - from.x, Mathf.Max(to.y - from.y, to.z - from.z)) / (MostBlocksWide * Side));
            wide = Vector3Int.zero;
            // (On an even grid of the world, or the skin would shimmer while the box round it grows.)
            for (int k = 0; k < 3; k++)
            {
                low[k] = Mathf.Floor(from[k] / (grid * Side)) * (grid * Side);
                wide[k] = Mathf.CeilToInt((to[k] - low[k]) / (grid * Side)) + 1;
            }
            int n = wide.x * wide.y * wide.z;
            if (n > blocks.Length) { results[Blocks] = -n; return false; }
            for (int i = 0; i < n; i++) blocks[i] = -1;
            return true;
        }

        int PlaceAt(int x, int y, int z, bool make)
        {
            int b = x / Side + wide.x * (y / Side + wide.y * (z / Side)), slot = blocks[b];
            if (slot < 0)
            {
                if (!make) return -1;
                slot = used++;
                if (slot < where.Length)
                {
                    where[slot] = new Vector3Int(x / Side, y / Side, z / Side);
                    for (int i = slot * InBlock; i < (slot + 1) * InBlock; i++) places[i] = new PoolPlace { point = -1 };
                }
                blocks[b] = slot;
            }
            return slot >= where.Length ? -1 : slot * InBlock + x % Side + Side * (y % Side + Side * (z % Side));
        }

        void Spread(int i)
        {
            // (A drop that was given slivers of others is a little larger.)
            float large = Mathf.Pow(Mathf.Max(0.2f, mass[i]), 1f / 3f), feels;
            if (state[i] == MeltJob.Solid) large *= Under;
            feels = spacing * Feels * Mathf.Max(0.8f, large);
            Vector3 p = shown[i];
            float over = floors[i] != 0 ? Vector3.Dot(p - floorAt[i], floorUp[i]) : float.MaxValue;
            bool lies = over < spacing * 1.3f && state[i] != MeltJob.Solid;
            // (The rim of a pool runs out flat, and a drop by itself is a dome.)
            float stem = Mathf.Lerp(over, 0f, rim[i]), top = Mathf.Lerp(over + spacing * Thick, spacing * Dome, rim[i]), flat = spacing * Thick / Mathf.Max(1e-5f, top - stem);
            float down = lies ? over + grid * 1.5f : feels;
            var drop = new Drop { i = i, at = p, large = large, feels = feels, over = over, stem = stem, flat = flat, lies = lies };
            int x0 = Mathf.CeilToInt((p.x - feels - low.x) / grid), x1 = Mathf.FloorToInt((p.x + feels - low.x) / grid);
            int y0 = Mathf.CeilToInt((p.y - Mathf.Max(down, feels) - low.y) / grid), y1 = Mathf.FloorToInt((p.y + feels - low.y) / grid);
            int z0 = Mathf.CeilToInt((p.z - feels - low.z) / grid), z1 = Mathf.FloorToInt((p.z + feels - low.z) / grid);
            for (int z = z0; z <= z1; z++)
                for (int y = Mathf.Max(0, y0); y <= y1; y++)
                    for (int x = x0; x <= x1; x++) FeelAt(x, y, z, drop);
        }

        // One drop as the grid feels it: how large it is and how far it reaches, and how high it is over the floor it lies on.
        struct Drop
        {
            public int i;
            public Vector3 at;
            public float large, feels, over, stem, flat;
            public bool lies;
        }

        void FeelAt(int x, int y, int z, Drop drop)
        {
            Vector3 at = low + new Vector3(x, y, z) * grid, way = at - drop.at;
            // On the floor it is a column down into it, and no ball with a gap under it.
            if (drop.lies) way.y = Mathf.Max(0f, way.y + drop.over - drop.stem) * drop.flat;
            float s = way.sqrMagnitude / (drop.feels * drop.feels);
            if (s < 1f) Feel(PlaceAt(x, y, z, true), drop.i, drop.large, way, (1f - s) * (1f - s) * (1f - s) * mass[drop.i]);
        }

        // A place feels a drop. (way: where the drop is, as seen from the place.)
        void Feel(int k, int drop, float large, Vector3 way, float w)
        {
            if (k < 0) return;
            var place = places[k];
            place.middle += way * w; place.marks += marks[drop] * w; place.weight += w; place.size += large * w; place.heat += heat[drop] * w;
            places[k] = place;
        }

        // How far inside (below 0) or outside a place is.
        float Field(int k)
        {
            if (k < 0) return spacing;
            var place = places[k];
            if (place.weight < 1e-6f) return spacing;
            float far = place.middle.magnitude / place.weight, thick = spacing * Thick * place.size / place.weight;
            // (At the edge of what a drop is felt, few weigh in: the skin closes there, and leaves no crumbs.)
            return far - thick * Mathf.Clamp01(place.weight * 6f);
        }

        void PlacePoints(int b)
        {
            Vector3Int from = where[b] * Side;
            for (int i = 0; i < InBlock; i++)
            {
                int x = from.x + i % Side, y = from.y + i / Side % Side, z = from.z + i / (Side * Side);
                if (x + 1 >= wide.x * Side || y + 1 >= wide.y * Side || z + 1 >= wide.z * Side) continue;
                float f0 = Field(PlaceAt(x, y, z, false)), f1 = Field(PlaceAt(x + 1, y, z, false)),
                    f2 = Field(PlaceAt(x, y + 1, z, false)), f3 = Field(PlaceAt(x + 1, y + 1, z, false));
                float f4 = Field(PlaceAt(x, y, z + 1, false)), f5 = Field(PlaceAt(x + 1, y, z + 1, false)),
                    f6 = Field(PlaceAt(x, y + 1, z + 1, false)), f7 = Field(PlaceAt(x + 1, y + 1, z + 1, false));
                int inside = In(f0) + In(f1) + In(f2) + In(f3) + In(f4) + In(f5) + In(f6) + In(f7);
                if (inside == 0 || inside == 8) continue;
                Vector3 sum = Vector3.zero;
                int n = 0;
                Cross(f0, f1, new Vector3(0, 0, 0), 0, ref sum, ref n);
                Cross(f2, f3, new Vector3(0, 1, 0), 0, ref sum, ref n);
                Cross(f4, f5, new Vector3(0, 0, 1), 0, ref sum, ref n);
                Cross(f6, f7, new Vector3(0, 1, 1), 0, ref sum, ref n);
                Cross(f0, f2, new Vector3(0, 0, 0), 1, ref sum, ref n);
                Cross(f1, f3, new Vector3(1, 0, 0), 1, ref sum, ref n);
                Cross(f4, f6, new Vector3(0, 0, 1), 1, ref sum, ref n);
                Cross(f5, f7, new Vector3(1, 0, 1), 1, ref sum, ref n);
                Cross(f0, f4, new Vector3(0, 0, 0), 2, ref sum, ref n);
                Cross(f1, f5, new Vector3(1, 0, 0), 2, ref sum, ref n);
                Cross(f2, f6, new Vector3(0, 1, 0), 2, ref sum, ref n);
                Cross(f3, f7, new Vector3(1, 1, 0), 2, ref sum, ref n);
                Vector3 w = sum / n;
                int k = b * InBlock + i;
                var place = places[k];
                place.point = points;
                places[k] = place;
                if (points < outAt.Length)
                {
                    outAt[points] = low + (new Vector3(x, y, z) + w) * grid;
                    var slope = new Vector3(
                        Mix(f1 - f0, f3 - f2, f5 - f4, f7 - f6, w.y, w.z),
                        Mix(f2 - f0, f3 - f1, f6 - f4, f7 - f5, w.x, w.z),
                        Mix(f4 - f0, f5 - f1, f6 - f2, f7 - f3, w.x, w.y));
                    outNormal[points] = slope = slope.sqrMagnitude > 1e-14f ? slope.normalized : Vector3.up;
                    // (Onto the skin itself, or a small drop would be a box.)
                    float off = Mathf.Lerp(Mix(f0, f1, f2, f3, w.x, w.y), Mix(f4, f5, f6, f7, w.x, w.y), w.z);
                    outAt[points] -= slope * Mathf.Clamp(off, -grid * 0.5f, grid * 0.5f);
                    outHeat[points] = HeatAt(x, y, z, w);
                }
                points++;
            }
        }

        static int In(float field) => field < 0f ? 1 : 0;

        static float Mix(float a, float b, float c, float d, float u, float v) => Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);

        static void Cross(float a, float b, Vector3 from, int axis, ref Vector3 sum, ref int n)
        {
            if ((a < 0f) == (b < 0f)) return;
            from[axis] = a / (a - b);
            sum += from;
            n++;
        }

        Vector4 HeatAt(int x, int y, int z, Vector3 w)
        {
            float weights = 0f, hot = 0f;
            Vector3 was = Vector3.zero;
            for (int k = 0; k < 8; k++)
            {
                int o = PlaceAt(x + (k & 1), y + ((k >> 1) & 1), z + (k >> 2), false);
                if (o < 0) continue;
                float share = Geometry.Share(w, k);
                weights += places[o].weight * share; hot += places[o].heat * share; was += places[o].marks * share;
            }
            if (weights < 1e-9f) return new Vector4(HeatLimits.Cold, 0f, 0f, 0f);
            was /= weights;
            return new Vector4 { x = hot / weights, y = was.x, z = was.y, w = was.z };
        }

        int NextAlong(int axis, int x, int y, int z) => PlaceAt(x + (axis == 0 ? 1 : 0), y + (axis == 1 ? 1 : 0), z + (axis == 2 ? 1 : 0), false);

        // Every edge of the grid that the skin crosses is a face between the four boxes round it.
        void PlaceCorners(int b)
        {
            Vector3Int from = where[b] * Side;
            for (int i = 0; i < InBlock; i++)
            {
                int x = from.x + i % Side, y = from.y + i / Side % Side, z = from.z + i / (Side * Side);
                if (x == 0 || y == 0 || z == 0) continue;
                bool inside = Field(b * InBlock + i) < 0f;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (inside != Field(NextAlong(axis, x, y, z)) < 0f) PlaceFace(x, y, z, axis, inside);
                }
            }
        }

        void PlaceFace(int x, int y, int z, int axis, bool inside)
        {
            int ux = axis == 0 ? 0 : 1, uy = axis == 0 ? 1 : 0;                   // the two ways across the edge
            int vy = axis == 2 ? 1 : 0, vz = axis == 2 ? 0 : 1;
            int p0 = Point(x, y, z), p1 = Point(x - ux, y - uy, z), p2 = Point(x - ux, y - uy - vy, z - vz), p3 = Point(x, y - vy, z - vz);
            if (p0 < 0 || p1 < 0 || p2 < 0 || p3 < 0 || corners + 6 > outCorners.Length) return;
            // (y runs the other way round than x and z.)
            if (inside == (axis != 1)) { Face(p0, p1, p2); Face(p0, p2, p3); }
            else { Face(p0, p2, p1); Face(p0, p3, p2); }
        }

        int Point(int x, int y, int z)
        {
            int k = PlaceAt(x, y, z, false);
            return k < 0 ? -1 : places[k].point;
        }

        void Face(int a, int b, int c)
        {
            outCorners[corners++] = a; outCorners[corners++] = b; outCorners[corners++] = c;
        }
    }
}
