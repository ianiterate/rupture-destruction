// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    /// <summary>A stretch of cold points that move as one, or not at all.</summary>
    struct SoftBlock
    {
        public Quaternion turn;
        public Vector3 middle, x, y, z;
        public float mass, ease;
        public byte held;
    }

    /// <summary>All that hangs together, hot and cold.</summary>
    struct SoftPart
    {
        public Quaternion turn;
        public Vector3 middle, shift, spin, along, across;       // along, across: how hard it is to turn (the matrix of its inertia)
        public Vector3 was, x, y, z;
        public float mass;
        public byte held;

        // How a point of it goes along with the whole.
        internal readonly Vector3 Moves(Vector3 point) => shift + Vector3.Cross(spin, point - middle);
    }

    /// <summary>
    /// One step of a hot mesh. Every hot point and those beside it keep their shape as well as they can (they are matched to
    /// the shape they had, turned as they are now), and the hotter they are the sooner they take the shape they are pulled
    /// into for their own. What is cold moves as one stiff block with everything cold it is joined to. Cells out of which all
    /// has melted join nothing any more (see <see cref="MeltJob"/>).
    /// </summary>
    [BurstCompile]
    internal partial struct SoftJob : IJob
    {
        const int Rounds = 10;
        const float Fastest = 4f;            // m/s
        const float Shortest = 0.62f, Farthest = 1.7f;              // of the distance two neighbours had
        const float Stiff = 0.3f;            // of its strength lost: up to there it bends no more than cold metal
        const float Tough = 0.4f;            // of the speed it bends at, lost in a fiftieth of a second
        const float Yields = 0.02f;          // of that distance: pulled out of shape by less, it goes back
        internal const float Little = 0.03f; // of what a cell held: with less left in it, it holds nothing together
        internal const byte Hangs = 1, Stands = 2;                  // how a point is held
        internal const int Shared = 4;       // cells that two neighbours can have in common

        [ReadOnly] public NativeArray<int> first, member, corners, shared;
        [ReadOnly] public NativeArray<float> length, left;       // left: per cell, the share of what it held that is still solid
        [ReadOnly] public NativeArray<byte> held, floors;
        [ReadOnly] public NativeArray<Vector3> start, floorAt, floorUp;
        public NativeArray<Vector3> at, next, goal, speed, rest, blockRest, before, shape;     // shape: of all of it, as it has been bent so far

        public NativeArray<float> heat, soft, warmer, outcome, mass;
        public NativeArray<byte> joined;     // per pair of neighbours, whether a cell still holds them together
        public NativeArray<Quaternion> turn, lies;       // lies: how the part it is of has turned
        public NativeArray<int> goals, block, queue, part, state;     // state: how many blocks, a sum that tells whether they are still the same, how many parts
        public NativeArray<SoftPart> parts;
        public NativeArray<SoftBlock> blocks;
        public HeatLimits limits;
        public Vector3 gravity, cell;
        public float flow, coolTime, time, each;     // each: what a cell gives each of its corners, kg
        public byte whole;                   // 1: it carries its own weight, however hot, until it melts
        public byte eaten;                   // 1: some of it may have melted, 2: it has

        // (Nothing is left of any cell it is a corner of.)
        bool Gone(int i) => mass[i] <= 0f;
        // (What has lost a little of its strength bends no more than what is cold: it would look like rubber.)
        bool Hot(int i) => soft[i] > Stiff && mass[i] > 0f;

        public void Execute()
        {
            if (eaten != 0) Weigh();
            if (eaten != 0 || state[2] == 0) FindParts();
            Spread();
            FindBlocks();
            outcome[0] = 0f;
            if (!CanMove())
            {
                outcome[2] = 0f;
                for (int i = 0; i < at.Length; i++) speed[i] = Vector3.zero;
                return;
            }
            outcome[2] = 1f;
            Fall();
            for (int round = 0; round < Rounds; round++)
            {
                before.CopyFrom(next);
                KeepShape();
                // (There and back by turns: always in the same order, it would lean over to one side.)
                KeepDistance((round & 1) != 0);
                KeepVolume((round & 1) != 0);
                if (whole != 0) KeepWhole();
                Stay();
                StayAbove();
                MoveBlocks();
            }
            Settle();
        }

        // What is left of each cell weighs on its corners, and holds them together.
        void Weigh()
        {
            for (int i = 0; i < mass.Length; i++) mass[i] = 0f;
            for (int c = 0; c < left.Length; c++)
                if (left[c] > Little)
                    for (int k = 0; k < 8; k++) mass[corners[c * 8 + k]] += each * left[c];
            for (int k = 0; k < member.Length; k++) if (joined[k] != 0 && LetsGo(k)) joined[k] = 0;
        }

        // Whether nothing worth it is left of any of the cells that two neighbours have in common.
        bool LetsGo(int k)
        {
            float most = 0f;
            bool none = true;
            for (int s = k * Shared; s < (k + 1) * Shared; s++)
            {
                if (shared[s] < 0) continue;
                none = false;
                most = Mathf.Max(most, left[shared[s]]);
            }
            return !none && most <= Little;
        }

        // Heat goes from each point to those beside it, and out of all of them.
        void Spread()
        {
            float most = HeatLimits.Cold, stays = Mathf.Exp(-time / Mathf.Max(0.05f, coolTime)), passes = 1f - Mathf.Exp(-time * 0.25f);
            for (int i = 0; i < heat.Length; i++)
            {
                float sum = 0f;
                int n = 0;
                for (int k = first[i]; k < first[i + 1]; k++) if (joined[k] != 0) { sum += heat[member[k]]; n++; }
                warmer[i] = heat[i] + (sum / n - heat[i]) * passes;
            }
            for (int i = 0; i < heat.Length; i++)
            {
                heat[i] = HeatLimits.Cold + (warmer[i] - HeatLimits.Cold) * stays;
                soft[i] = 1f - limits.StrengthAt(heat[i]);
                if (mass[i] > 0f) most = Mathf.Max(most, heat[i]);
            }
            outcome[1] = most;
        }

        // How freely a point goes where it is pulled: not at all when it has just begun to soften.
        float Ease(int i) => Mathf.Min(1f, soft[i] * Mathf.Sqrt(soft[i]) * flow);

        // (A block that touches nothing hot hangs on nothing: it falls freely.)
        float EaseOf(int i) => block[i] < 0 ? Ease(i) : blocks[block[i]].ease < 0f ? 1f : blocks[block[i]].ease;

        // (What only stands on something is not joined to it: it can topple once it melts.)
        bool Held(int i) => held[i] == Hangs || (held[i] == Stands && eaten < 2);

        bool Fixed(int i) => Held(i) || Gone(i) || (block[i] >= 0 && blocks[block[i]].held != 0);

        bool CanMove()
        {
            for (int i = 0; i < at.Length; i++) if (!Fixed(i)) return true;
            return false;
        }

        void Fall()
        {
            Measure(true);
            float bends = Mathf.Pow(Mathf.Clamp(1f - Tough / Mathf.Max(0.1f, flow), 0.05f, 1f), time * 50f);
            for (int i = 0; i < at.Length; i++)
            {
                next[i] = at[i];
                if (Fixed(i)) { speed[i] = Vector3.zero; continue; }
                Vector3 way = speed[i] * time;
                if (!IsFree(i)) { next[i] += (way + gravity * (time * time)) * EaseOf(i); continue; }
                // (What nothing holds falls and turns over as fast as anything does. But it is tough: it bends slowly.)
                Vector3 along = parts[part[i]].Moves(at[i]);
                next[i] += along + (way - along) * Mathf.Min(EaseOf(i), bends) + gravity * (time * time);
            }
        }

        // Each hot point with its neighbours is put back into its shape, turned as they lie now.
        void KeepShape()
        {
            for (int i = 0; i < at.Length; i++) { goal[i] = Vector3.zero; goals[i] = 0; }
            for (int i = 0; i < at.Length; i++)
            {
                if (!Hot(i) || !Middles(i, out var now, out var was)) continue;
                var q = Turned(i, now, was);
                turn[i] = q;
                for (int k = first[i]; k < first[i + 1]; k++)
                {
                    int o = member[k];
                    if (joined[k] == 0) continue;
                    goal[o] += now + q * (rest[k] - was);
                    goals[o]++;
                }
            }
            for (int i = 0; i < at.Length; i++) if (goals[i] > 0 && !Fixed(i)) next[i] = goal[i] / goals[i];
        }

        bool Middles(int i, out Vector3 now, out Vector3 was)
        {
            now = was = Vector3.zero;
            float sum = 0f;
            for (int k = first[i]; k < first[i + 1]; k++)
            {
                int o = member[k];
                if (joined[k] == 0) continue;
                now += next[o] * mass[o]; was += rest[k] * mass[o]; sum += mass[o];
            }
            if (sum <= 0f) return false;
            now /= sum; was /= sum;
            return true;
        }

        Quaternion Turned(int i, Vector3 now, Vector3 was)
        {
            Vector3 x = Vector3.zero, y = Vector3.zero, z = Vector3.zero;
            for (int k = first[i]; k < first[i + 1]; k++)
            {
                int o = member[k];
                if (joined[k] == 0) continue;
                Vector3 p = (next[o] - now) * mass[o], r = rest[k] - was;
                x += p * r.x; y += p * r.y; z += p * r.z;
            }
            return Extract(x, y, z, turn[i], 3);
        }

        // The turn in a matrix (its columns), found from the turn it had before (after Mueller and others, 2016).
        static Quaternion Extract(Vector3 x, Vector3 y, Vector3 z, Quaternion q, int rounds)
        {
            for (int round = 0; round < rounds; round++)
            {
                Vector3 a = q * new Vector3(1f, 0f, 0f), b = q * new Vector3(0f, 1f, 0f), c = q * new Vector3(0f, 0f, 1f);
                Vector3 way = (Vector3.Cross(a, x) + Vector3.Cross(b, y) + Vector3.Cross(c, z)) / (Mathf.Abs(Vector3.Dot(a, x) + Vector3.Dot(b, y) + Vector3.Dot(c, z)) + 1e-9f);
                float angle = Mathf.Sqrt(Vector3.Dot(way, way));
                if (angle < 1e-7f) break;
                float s = Mathf.Sin(angle * 0.5f) / angle;
                q = new Quaternion(way.x * s, way.y * s, way.z * s, Mathf.Cos(angle * 0.5f)) * q;
                float size = 1f / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
                q = new Quaternion(q.x * size, q.y * size, q.z * size, q.w * size);
            }
            return q;
        }

        // Neighbours are never squeezed into each other nor pulled far apart: it bulges, and runs out over the floor.
        void KeepDistance(bool back)
        {
            for (int n = 0; n < at.Length; n++)
            {
                int i = back ? at.Length - 1 - n : n;
                if (!Hot(i)) continue;
                for (int k = first[i] + 1; k < first[i + 1]; k++)
                {
                    int o = member[k];
                    if (joined[k] != 0 && (o >= i || !Hot(o))) KeepDistance(i, o, length[k]);
                }
            }
        }

        void KeepDistance(int i, int o, float then)
        {
            Vector3 way = next[o] - next[i];
            float far = way.magnitude, wanted = Mathf.Clamp(far, then * Shortest, then * Farthest), off = far - wanted;
            if (off * off < 1e-12f) return;
            way = far > 1e-6f ? way / far : (start[o] - start[i]) / then;
            float mine = Fixed(i) ? 0f : 1f / mass[i], theirs = Fixed(o) ? 0f : 1f / mass[o];
            if (mine + theirs <= 0f) return;
            way *= off / (mine + theirs);
            next[i] += way * mine;
            next[o] -= way * theirs;
        }

        // Metal gives way, but it does not shrink: what is pressed down in one direction goes out in the others.
        void KeepVolume(bool back)
        {
            float size = cell.x * cell.y * cell.z;
            for (int n = 0; n < left.Length; n++)
            {
                int c = back ? left.Length - 1 - n : n;
                if (left[c] > Little) KeepVolume(c, size);
            }
        }

        void KeepVolume(int c, float size)
        {
            Vector3 x = Vector3.zero, y = Vector3.zero, z = Vector3.zero, middle = Vector3.zero;
            bool hot = false;
            for (int k = 0; k < 8; k++)
            {
                int i = corners[c * 8 + k];
                Vector3 p = next[i] * 0.25f;
                middle += p * 0.5f;
                x += (k & 1) != 0 ? p : -p; y += (k & 2) != 0 ? p : -p; z += (k & 4) != 0 ? p : -p;
                hot |= Hot(i);
            }
            if (!hot) return;
            float share = Vector3.Dot(x, Vector3.Cross(y, z)) / size;
            if (Mathf.Abs(share - 1f) < 0.002f) return;
            float by = (Mathf.Pow(Mathf.Clamp(share, 0.3f, 2f), -1f / 3f) - 1f) * 0.35f;
            for (int k = 0; k < 8; k++)
            {
                int i = corners[c * 8 + k];
                if (!Fixed(i) && block[i] < 0) next[i] += (next[i] - middle) * by;
            }
        }

        void StayAbove()
        {
            for (int i = 0; i < at.Length; i++)
            {
                if (floors[i] == 0 || Fixed(i)) continue;
                float deep = Vector3.Dot(next[i] - floorAt[i], floorUp[i]);
                if (deep >= 0f) continue;
                next[i] -= floorUp[i] * deep;
                // (It hardly slides.)
                Vector3 went = next[i] - at[i];
                Vector3 along = went - floorUp[i] * Vector3.Dot(went, floorUp[i]);
                next[i] -= along * 0.2f;
            }
        }

        void Settle()
        {
            float farthest = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                if (Fixed(i)) continue;
                Vector3 went = next[i] - at[i];
                float far = went.magnitude;
                // (It does not spring: it gains no more speed than its weight and its length give it.)
                float most = Mathf.Min(Fastest, speed[i].magnitude + gravity.magnitude * time * 2.5f) * time;
                if (far > most) { went *= most / far; far = most; }
                farthest = Mathf.Max(farthest, far);
                speed[i] = went * (0.97f / time);
                at[i] += went;
            }
            outcome[0] = farthest;
            if (whole != 0) BendWhole();
            for (int i = 0; i < at.Length; i++) next[i] = at[i];
            for (int i = 0; i < at.Length; i++) if (Hot(i)) Forget(i);
        }

        // The hotter, the sooner it forgets the shape it had.
        void Forget(int i)
        {
            if (!Middles(i, out var now, out var was)) return;
            float takes = 1f - Mathf.Exp(-time * 12f * flow * soft[i] * soft[i]);
            var back = Quaternion.Inverse(turn[i]);
            for (int k = first[i]; k < first[i + 1]; k++)
            {
                int o = member[k];
                if (joined[k] == 0) continue;
                Vector3 off = back * (at[o] - now) - (rest[k] - was);
                float far = off.magnitude, more = far - Yields * length[k];
                if (more > 0f) rest[k] += off * (takes * more / far);
            }
        }
    }
}
