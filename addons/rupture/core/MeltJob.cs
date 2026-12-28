// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>A heat that a meltable object was held in since the last step.</summary>
    struct HeatFelt
    {
        public Vector3 at;                   // in the object's own space
        public float radius, temperature, seconds;
        public byte inside;                  // the middle of the heat lies in the object: it comes from all sides
    }

    /// <summary>
    /// One step of what a hot mesh melts into. The whole of it is shared out over drops that lie in an even grid. While one is
    /// solid it goes along with the mesh. Those at the surface that the heat falls on melt first, so it is eaten from the hot
    /// side inwards, and each that has melted runs: the drops keep their distance as the parts of a liquid do, cling together,
    /// run down over what is still solid and over the floor, and get thicker as they cool, until they set where they lie.
    /// </summary>
    [BurstCompile]
    internal partial struct MeltJob : IJob
    {
        /// <summary>What a drop can be. (Stuck: set on what is still solid, with which it goes along.)</summary>
        internal const byte Solid = 0, Runs = 1, Set = 2, Gone = 3, Stuck = 4;

        /// <summary>How many numbers it gives back, and which they are.</summary>
        internal const int Results = 10, Running = 0, HottestDrop = 1, SolidShare = 2, GlowX = 3, GlowY = 4, GlowZ = 5, GlowPower = 6, Changed = 7, Fastest = 8, GlowHeat = 9;

        const float Overheat = 90f;          // degrees over melting that what is still solid can get
        const float Hotter = 150f;           // degrees over melting that what runs can get
        const float Eats = 0.05f;            // m/s: how fast 1000 degrees over melting eat into a face of steel
        const float Tears = 1.45f;           // times as long as it was: soft metal that is drawn out so far tears
        const float FadesIn = 0.8f;          // s: how soon a new pattern lies on what runs
        const float Crusts = 150f;           // degrees under melting at which a crust begins to form
        const float Last = 0.25f;            // of a cell of the lattice
        const float SteelSeconds = 4f;       // HeatLimits.seconds of steel, for which that is

        [ReadOnly] public NativeArray<int> corners;
        [ReadOnly] public NativeArray<Vector3> latticeAt;
        public NativeArray<float> latticeHeat;
        [ReadOnly] public NativeArray<HeatFelt> felt;
        public int feltCount;

        [ReadOnly] public NativeArray<int> node;
        public NativeArray<int> cell;        // of the lattice, that it hangs in, and where in it
        public NativeArray<Vector3> within;
        public NativeArray<Vector3> marks;   // by its place here the crust on it is drawn: where it lay at first, until it runs
        [ReadOnly] public NativeArray<byte> floors;
        [ReadOnly] public NativeArray<Vector3> floorAt, floorUp, wallAt, wallUp;
        public NativeArray<float> mass, melted, heat, density, pull;
        public NativeArray<float> rim;       // how much a drop lies at the edge of a pool, for the picture
        public NativeArray<byte> state;
        public NativeArray<byte> bare;       // solid, and what lay beside it has melted away: the melt covers it, for the picture
        public NativeArray<Vector3> at, speed, next, shift, shown;
        public NativeArray<int> who;         // per place in the grid its drop, or -1
        public NativeArray<float> full;      // per place in the grid, how much of it is still solid
        public NativeArray<float> cellFull, cellLeft;     // per cell of the lattice, what it held at first and the share that is left
        public NativeArray<int> heads, link, near, nearCount;
        public NativeArray<float> results;

        public Matrix4x4 toWorld;
        public Vector3 cellSize;
        public Vector3 gravity;              // world, m/s2
        public HeatLimits limits;
        public Vector3Int size;
        public float whole;                  // how many full drops all of it makes
        public float spacing, restDensity, flow, coolTime, time;

        public void Execute()
        {
            results[Changed] = 0f;
            CoolSolid();
            CarrySolid();
            Eat();
            int running = 0;
            for (int i = 0; i < state.Length; i++) if (state[i] == Runs) running++;
            if (running > 0) Flow();
            Cool();
            CarryMarks();
            Count();
            Glow();
        }

        // The pattern on what runs flows along with it and fades into a new one: it would be drawn out into threads. A crust keeps its own.
        void CarryMarks()
        {
            float fresh = 1f - Mathf.Exp(-time / FadesIn);
            var back = toWorld.inverse;
            for (int i = 0; i < state.Length; i++)
                if (state[i] == Runs || (state[i] != Gone && state[i] != Solid && heat[i] > limits.melts - Crusts))
                    marks[i] = Vector3.Lerp(marks[i], back.MultiplyPoint3x4(at[i]), fresh);
        }

        float Hold(NativeArray<float> of, int i)
        {
            Vector3 w = within[i];
            float sum = 0f;
            for (int k = 0; k < 8; k++) sum += of[corners[cell[i] * 8 + k]] * Geometry.Share(w, k);
            return sum;
        }

        // What is solid is never much hotter than it melts at: more heat goes into melting it.
        void CoolSolid()
        {
            for (int i = 0; i < latticeHeat.Length; i++) latticeHeat[i] = Mathf.Min(latticeHeat[i], limits.melts + Overheat);
        }

        void CarrySolid()
        {
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Stuck && cellLeft[cell[i]] <= SoftJob.Little) Loosen(i);
                if (state[i] != Solid && state[i] != Stuck) continue;
                Vector3 to = toWorld.MultiplyPoint3x4(Own(i));
                speed[i] = (to - at[i]) / time;
                shown[i] = at[i] = to;
                if (state[i] == Solid) heat[i] = Hold(latticeHeat, i);
            }
        }

        // The hot side first, edges before faces, and nothing that has solid metal all round it.
        void Eat()
        {
            float layer = spacing / (Eats * (SteelSeconds / Mathf.Max(0.1f, limits.seconds)));
            for (int i = 0; i < state.Length; i++) if (state[i] == Solid && heat[i] >= limits.melts) EatInto(i, layer);
            for (int i = 0; i < state.Length; i++) if (state[i] == Solid && (melted[i] >= 1f || (heat[i] > limits.fails && IsTorn(cell[i])))) Release(i);
        }

        void EatInto(int i, float layer)
        {
            float open = Open(i, out var side);
            if (open <= 0f) return;
            Vector3 own = Own(i);
            // (The last of it, with melt all round, goes quickly.)
            float takes = (cellLeft[cell[i]] < Last ? 1.5f : 0.12f) * time * (heat[i] - limits.melts) / Overheat;
            for (int k = 0; k < feltCount; k++)
            {
                var one = felt[k];
                Vector3 way = one.at - own;
                float far = way.magnitude, over = RuptureHeat.Share(one.temperature, far, one.radius) - limits.melts;
                if (over <= 0f) continue;
                float faces = one.inside != 0 ? 0.7f : 0.15f + 0.85f * Mathf.Max(0f, far > 1e-4f ? Vector3.Dot(way, side) / far : 0f);
                takes += one.seconds * faces * over / 1000f;
            }
            // (Its underside lies on the floor, out of the heat.)
            if (floors[i] != 0 && Vector3.Dot(at[i] - floorAt[i], floorUp[i]) < spacing) takes *= 0.3f;
            melted[i] = Mathf.Min(1f, melted[i] + open * takes / layer);
            full[node[i]] = mass[i] * (1f - melted[i]);
            results[Changed] = 1f;
        }

        // Its cell is drawn out thin: what was in it runs, and holds nothing any more.
        bool IsTorn(int c)
        {
            Edges(c, out var x, out var y, out var z);
            return x.magnitude > cellSize.x * Tears || y.magnitude > cellSize.y * Tears || z.magnitude > cellSize.z * Tears;
        }

        Vector3 Own(int i)
        {
            Vector3 w = within[i], p = Vector3.zero;
            for (int k = 0; k < 8; k++) p += latticeAt[corners[cell[i] * 8 + k]] * Geometry.Share(w, k);
            return p;
        }

        // How much of a drop lies open, and to which side.
        float Open(int i, out Vector3 side)
        {
            side = Vector3.zero;
            float around = 0f;
            for (int k = 0; k < 27; k++)
            {
                if (k == 13) continue;
                int x = k % 3 - 1, y = k / 3 % 3 - 1, z = k / 9 - 1;
                float there = full[node[i] + x + size.x * (y + size.y * z)];
                around += there;
                side -= new Vector3(x, y, z) * there;
            }
            float length = side.magnitude;
            if (length > 1e-5f) side /= length;
            return Mathf.Clamp01((1f - around / 26f) * 2.4f - 0.12f);
        }

        // It lets go. (A sliver goes into the drop beside it: a liquid of crumbs would be dear, and no better.)
        void Release(int i)
        {
            full[node[i]] = 0f;
            if (mass[i] < 0.45f)
            {
                int best = -1;
                for (int k = 0; k < 27; k++)
                {
                    int o = who[node[i] + k % 3 - 1 + size.x * (k / 3 % 3 - 1 + size.y * (k / 9 - 1))];
                    if (o < 0 || o == i || state[o] == Gone || mass[o] > 1.3f || (at[o] - at[i]).sqrMagnitude > 4f * spacing * spacing) continue;
                    if (best < 0 || mass[o] > mass[best]) best = o;
                }
                if (best >= 0) { mass[best] += mass[i]; mass[i] = 0f; state[i] = Gone; return; }
            }
            state[i] = Runs;
            speed[i] = Vector3.zero;
            if (melted[i] >= 1f) heat[i] = Mathf.Max(heat[i], limits.melts + 0.5f * Overheat);
            results[Changed] = 1f;
        }

        // Heat comes and goes, and passes between drops that touch. What lies open cools first: the rim of a pool, a thin run.
        void Cool()
        {
            float most = 0f;
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Solid || state[i] == Gone) continue;
                float now = HeatAfter(i);
                pull[i] = Mathf.Min(now, limits.melts + Hotter);
                most = Mathf.Max(most, now);
            }
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Solid || state[i] == Gone) continue;
                heat[i] = pull[i];
                if (state[i] != Runs && heat[i] > 0.5f * (limits.fails + limits.melts)) Loosen(i);
                else if (state[i] == Runs && heat[i] < limits.fails) Settle(i);
            }
            results[HottestDrop] = most;
        }

        // How hot a drop is after this step.
        float HeatAfter(int i)
        {
            float open = 1f - Mathf.Clamp01(density[i]), stays = Mathf.Exp(-time * (0.8f + 1.6f * open) / Mathf.Max(0.05f, coolTime));
            float now = HeatLimits.Cold + (heat[i] - HeatLimits.Cold) * stays, sum = 0f;
            int n = nearCount[i], others = 0;
            for (int k = 0; k < n; k++)
            {
                int o = near[i * MostNear + k];
                if (state[o] == Solid || state[o] == Gone) continue;
                sum += heat[o]; others++;
            }
            if (others > 0) now += (sum / others - now) * (1f - Mathf.Exp(-time * 1.2f));
            for (int k = 0; k < feltCount; k++)
            {
                var one = felt[k];
                now = limits.Warmed(now, RuptureHeat.Share(one.temperature, (toWorld.MultiplyPoint3x4(one.at) - at[i]).magnitude, one.radius), one.seconds);
            }
            return now;
        }

        void Loosen(int i) { state[i] = Runs; speed[i] = Vector3.zero; }

        // Cold enough to set: where it lies, or on what it clings to. In the air it goes on falling.
        void Settle(int i)
        {
            bool lies = floors[i] != 0 && Vector3.Dot(at[i] - floorAt[i], floorUp[i]) < spacing * 0.75f;
            int beside = -1;
            if (!lies) lies = LiesOnSet(i, out beside);
            if (!lies && beside < 0) return;
            speed[i] = Vector3.zero;
            state[i] = lies ? Set : Stuck;
            if (!lies) HangOn(i, beside);
        }

        // Whether a drop lies on one that has set. If not, the nearest one that is still solid or stuck to it.
        bool LiesOnSet(int i, out int beside)
        {
            beside = -1;
            float least = 1.6f * spacing * 1.6f * spacing;
            for (int k = 0; k < nearCount[i]; k++)
            {
                int o = near[i * MostNear + k];
                if (state[o] == Runs || state[o] == Gone) continue;
                Vector3 way = at[o] - at[i];
                if (way.sqrMagnitude >= least) continue;
                if (state[o] != Set) { least = way.sqrMagnitude; beside = o; }
                else if (Vector3.Dot(way, gravity) > 0f) return true;
            }
            return false;
        }

        // Its place in the cell of the one beside it, as that cell lies now.
        void HangOn(int i, int beside)
        {
            int c = cell[beside];
            Edges(c, out var x, out var y, out var z);
            Vector3 off = toWorld.inverse.MultiplyVector(at[i] - at[beside]), yz = Vector3.Cross(y, z), zx = Vector3.Cross(z, x), xy = Vector3.Cross(x, y);
            float volume = Vector3.Dot(x, yz);
            cell[i] = c;
            within[i] = within[beside] + (Mathf.Abs(volume) > 1e-9f ? new Vector3(Vector3.Dot(off, yz), Vector3.Dot(off, zx), Vector3.Dot(off, xy)) / volume : Vector3.zero);
        }

        void Edges(int c, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            x = y = z = Vector3.zero;
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = latticeAt[corners[c * 8 + k]] * 0.25f;
                x += (k & 1) != 0 ? p : -p; y += (k & 2) != 0 ? p : -p; z += (k & 4) != 0 ? p : -p;
            }
        }

        bool IsBare(int place) =>
            HasGone(place - 1) || HasGone(place + 1) || HasGone(place - size.x) || HasGone(place + size.x)
                || HasGone(place - (size.x * size.y)) || HasGone(place + (size.x * size.y));

        bool HasGone(int place) => who[place] >= 0 && state[who[place]] != Solid;

        void Count()
        {
            int running = 0;
            float solid = 0f, fastest = 0f;
            for (int c = 0; c < cellLeft.Length; c++) cellLeft[c] = 0f;
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Gone) continue;
                bare[i] = (byte)(state[i] == Solid && IsBare(node[i]) ? 1 : 0);
                if (state[i] == Solid)
                {
                    float left = mass[i] * (1f - melted[i]);
                    solid += left;
                    cellLeft[cell[i]] += left;
                }
                else if (state[i] == Runs) { running++; fastest = Mathf.Max(fastest, speed[i].magnitude); }
            }
            for (int c = 0; c < cellLeft.Length; c++) cellLeft[c] = cellFull[c] > 0f ? Mathf.Min(1f, cellLeft[c] / cellFull[c]) : -1f;
            results[Running] = running;
            results[SolidShare] = solid / whole;
            results[Fastest] = fastest;
        }

        // How much light all of it gives, from where, and how hot it looks there.
        void Glow()
        {
            float power = 0f, warm = 0f;
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Gone || heat[i] < HeatGlow.From) continue;
                float t = (heat[i] + 273f) / 1700f, gives = mass[i] * t * t * t * t;
                power += gives;
                middle += at[i] * gives;
                warm += heat[i] * gives;
            }
            results[GlowPower] = power * spacing * spacing * spacing;
            if (power > 0f) { middle /= power; warm /= power; }
            results[GlowX] = middle.x; results[GlowY] = middle.y; results[GlowZ] = middle.z; results[GlowHeat] = warm;
        }
    }
}
