// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // How the drops run: a liquid of parts that keep their distance (position based fluids, after Macklin and Mueller, 2013).
    // Everything here is in spacings of the grid, so that the numbers are the same for a small object as for a large one.
    internal partial struct MeltJob
    {
        internal const int MostNear = 56;
        internal const float Reach = 2f;     // how far a drop feels others
        const int Parts = 2, Rounds = 4;     // of a step, and tries in each
        const float Creeps = 0.7f, FallsAt = 6f;     // m/s
        const float Touches = 0.45f;         // how near the middle of a drop comes to the floor

        internal static float Weight(float squared)
        {
            float d = Reach * Reach - squared;
            return d <= 0f ? 0f : 315f / (64f * Mathf.PI * 512f) * d * d * d;    // (512: the reach to the ninth power)
        }

        static Vector3 Slope(Vector3 way)
        {
            float far = way.magnitude;
            if (far >= Reach || far < 1e-5f) return Vector3.zero;
            return way * (-45f / (Mathf.PI * 64f) * (Reach - far) * (Reach - far) / far);
        }

        void Flow()
        {
            float part = time / Parts;
            for (int turn = 0; turn < Parts; turn++)
            {
                for (int i = 0; i < state.Length; i++)
                {
                    if (state[i] == Runs)
                    {
                        speed[i] += gravity * part;
                        next[i] = (at[i] + speed[i] * part) / spacing;
                    }
                    else next[i] = at[i] / spacing;
                }
                FindNear();
                for (int round = 0; round < Rounds; round++) Part();
                Finish(part);
            }
            Smooth();
        }

        int Slot(int x, int y, int z) => (int)(((uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u) % (uint)heads.Length);

        static int PlaceOf(float along) => Mathf.FloorToInt(along / Reach);

        static bool LiesIn(Vector3 p, int x, int y, int z) => PlaceOf(p.x) == x && PlaceOf(p.y) == y && PlaceOf(p.z) == z;

        void FindNear()
        {
            for (int h = 0; h < heads.Length; h++) heads[h] = -1;
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Gone) continue;
                int h = Slot(PlaceOf(next[i].x), PlaceOf(next[i].y), PlaceOf(next[i].z));
                link[i] = heads[h];
                heads[h] = i;
            }
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Runs) nearCount[i] = FindNear(i);
                else if (state[i] == Solid || state[i] == Gone) nearCount[i] = 0;
            }
        }

        // Notes those near one drop. Returns how many.
        int FindNear(int i)
        {
            int n = 0, x = PlaceOf(next[i].x), y = PlaceOf(next[i].y), z = PlaceOf(next[i].z);
            for (int k = 0; k < 27; k++)
            {
                int cx = x + k % 3 - 1, cy = y + k / 3 % 3 - 1, cz = z + k / 9 - 1;
                // (Another place can share the slot, and one place must not be seen twice.)
                for (int o = heads[Slot(cx, cy, cz)]; o >= 0 && n < MostNear; o = link[o])
                    if (o != i && LiesIn(next[o], cx, cy, cz) && (next[o] - next[i]).sqrMagnitude < Reach * Reach) near[i * MostNear + n++] = o;
            }
            return n;
        }

        // Where it is too dense the drops push each other away.
        void Part()
        {
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] == Runs) Press(i);
                else pull[i] = 0f;
            }
            for (int i = 0; i < state.Length; i++) shift[i] = state[i] == Runs ? PushOn(i) : Vector3.zero;
            for (int i = 0; i < state.Length; i++) if (state[i] == Runs) next[i] = StayOut(i, next[i] + shift[i]);
        }

        // How dense it is round a drop, and how hard it so pushes.
        void Press(int i)
        {
            float dense = mass[i] * Weight(0f), sum = 0f;
            Vector3 mine = Vector3.zero;
            for (int k = 0; k < nearCount[i]; k++)
            {
                int o = near[i * MostNear + k];
                Vector3 way = next[i] - next[o];
                dense += mass[o] * Weight(way.sqrMagnitude);
                Vector3 slope = Slope(way) * (mass[o] / restDensity);
                mine += slope;
                if (state[o] == Runs) sum += slope.sqrMagnitude;
            }
            density[i] = dense / restDensity;
            float over = density[i] - 1f;
            pull[i] = over > 0f ? -over / (sum + mine.sqrMagnitude + 0.05f) : 0f;
        }

        Vector3 PushOn(int i)
        {
            Vector3 by = Vector3.zero;
            for (int k = 0; k < nearCount[i]; k++)
            {
                int o = near[i * MostNear + k];
                by += Slope(next[i] - next[o]) * ((pull[i] + (state[o] == Runs ? pull[o] : pull[i])) * mass[o] / restDensity);
            }
            return Vector3.ClampMagnitude(by, 0.4f);
        }

        Vector3 StayOut(int i, Vector3 p)
        {
            if (floors[i] != 0)
            {
                float deep = Vector3.Dot(p - floorAt[i] / spacing, floorUp[i]) - Touches;
                if (deep < 0f) p -= floorUp[i] * deep;
            }
            if (wallUp[i] != Vector3.zero)
            {
                float deep = Vector3.Dot(p - wallAt[i] / spacing, wallUp[i]) - Touches;
                if (deep < 0f && deep > -2f) p -= wallUp[i] * deep;
            }
            return p;
        }

        // How thick it is: 0 as it melts, 1 when it is about to set.
        float Thick(int i)
        {
            float t = Mathf.Clamp01((limits.melts - heat[i]) / Mathf.Max(1f, limits.melts - limits.fails));
            return t * t * (3f - 2f * t);
        }

        void Finish(float part)
        {
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] != Runs) continue;
                // (Being pushed out of each other turns them aside, but does not throw them.)
                speed[i] = Vector3.ClampMagnitude((next[i] * spacing - at[i]) / part, Mathf.Clamp(speed[i].magnitude, Creeps, FallsAt));
            }
            for (int i = 0; i < state.Length; i++) shift[i] = state[i] == Runs ? HeldBack(i, part) : Vector3.zero;
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] != Runs) continue;
                speed[i] += shift[i];
                at[i] = next[i] * spacing;
            }
        }

        // What those beside it, its own skin and the floor do to the speed of a drop.
        Vector3 HeldBack(int i, float part)
        {
            float thick = Thick(i), weights = 0f, dragged = 0f;
            Vector3 with = Vector3.zero, middle = Vector3.zero, change = Vector3.zero;
            for (int k = 0; k < nearCount[i]; k++)
            {
                int o = near[i * MostNear + k];
                float w = mass[o] * Weight((next[i] - next[o]).sqrMagnitude);
                weights += w;
                middle += next[o] * w;
                with += (state[o] == Set ? -speed[i] : speed[o] - speed[i]) * w;
                if (state[o] != Runs) dragged += w;
            }
            if (weights > 0f)
            {
                // It goes along with what is round it, the more the thicker it is.
                float along = Mathf.Clamp01((0.03f + 0.75f * thick) / Mathf.Sqrt(Mathf.Max(0.1f, flow)) + 0.35f * Mathf.Clamp01(dragged / restDensity));
                change += with / weights * along;
                // Its skin draws it together: a pool has a round rim, and a run ends in a drop.
                float open = Mathf.Clamp01(1f - density[i]);
                change += (middle / weights - next[i]) * (spacing * Clings * open * part);
            }
            if (floors[i] != 0 && Vector3.Dot(next[i] - floorAt[i] / spacing, floorUp[i]) < Touches + 0.1f)
            {
                Vector3 slides = speed[i] - floorUp[i] * Vector3.Dot(speed[i], floorUp[i]);
                change -= slides * Mathf.Clamp01((0.02f + 0.9f * thick) / Mathf.Max(0.1f, flow));
            }
            return change;
        }

        const float Clings = 250f;           // 1/s2: how hard its skin draws a drop back to those beside it

        // For the picture each drop is drawn towards the middle of those round it: a skin, and not a heap of balls.
        void Smooth()
        {
            for (int i = 0; i < state.Length; i++)
            {
                if (state[i] != Runs) continue;
                Vector3 sum = Vector3.zero, side = Vector3.zero;
                float weights = 0f, all = 0.02f;
                for (int k = 0; k < nearCount[i]; k++)
                {
                    int o = near[i * MostNear + k];
                    float w = mass[o] * Weight((next[i] - next[o]).sqrMagnitude);
                    side += (next[o] - next[i]) * w;
                    all += w;
                    if (state[o] == Solid) continue;
                    sum += at[o] * w;
                    weights += w;
                }
                side = side / all - floorUp[i] * Vector3.Dot(side / all, floorUp[i]);
                // (One that lies by itself is all rim.)
                rim[i] = Mathf.Max(Mathf.Clamp01(side.magnitude * 1.5f), 1f - Mathf.Clamp01(all / (0.3f * restDensity)));
                shown[i] = weights > 0.02f ? Vector3.Lerp(at[i], sum / weights, 0.75f) : at[i];
            }
        }
    }
}
