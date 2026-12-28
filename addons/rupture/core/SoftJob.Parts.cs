// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    // What moves as one: the cold points in stiff blocks, and all that hangs together in parts.
    internal partial struct SoftJob
    {
        const float Keeps = 0.6f;            // of the way back into the shape of the whole, in each round
        const float Bends = 2f;              // 1/s: how soon the whole takes the shape it was bent into

        // The cold points in blocks that hang together. Found again only when a point got hot or cold.
        void FindBlocks()
        {
            int now = SumOfStates();
            if (now != state[1])
            {
                state[1] = now;
                NumberBlocks();
            }
            for (int b = 0; b < state[0]; b++) SetEase(b, -1f);
            for (int i = 0; i < at.Length; i++) if (Hot(i)) EaseThoseBeside(i);
        }

        // Another number as soon as one point got hot or cold, or went.
        int SumOfStates()
        {
            int sum = 17 + eaten;
            for (int i = 0; i < at.Length; i++) sum = unchecked(sum * 31 + (Gone(i) ? 2 : Hot(i) ? 1 : 0));
            return sum;
        }

        void NumberBlocks()
        {
            int count = 0;
            for (int i = 0; i < at.Length; i++) block[i] = -1;
            for (int i = 0; i < at.Length; i++) if (block[i] < 0 && !Hot(i) && !Gone(i)) Gather(i, count++);
            state[0] = count;
        }

        void SetEase(int b, float ease)
        {
            var one = blocks[b];
            one.ease = ease;
            blocks[b] = one;
        }

        // A block goes as freely as the softest of what it hangs on.
        void EaseThoseBeside(int i)
        {
            for (int k = first[i]; k < first[i + 1]; k++)
            {
                int b = joined[k] == 0 ? -1 : block[member[k]];
                if (b >= 0) SetEase(b, Mathf.Max(blocks[b].ease, Ease(i)));
            }
        }

        void Gather(int from, int number)
        {
            int count = 0;
            queue[count++] = from;
            block[from] = number;
            var one = new SoftBlock { turn = Quaternion.identity };
            for (int q = 0; q < count; q++)
            {
                int i = queue[q];
                one.mass += mass[i];
                one.middle += at[i] * mass[i];
                if (Held(i)) one.held = 1;
                for (int k = first[i]; k < first[i + 1]; k++)
                {
                    int o = member[k];
                    if (joined[k] == 0 || block[o] >= 0 || Hot(o) || Gone(o)) continue;
                    block[o] = number;
                    queue[count++] = o;
                }
            }
            one.middle /= one.mass;
            for (int q = 0; q < count; q++) blockRest[queue[q]] = at[queue[q]] - one.middle;
            blocks[number] = one;
        }

        void MoveBlocks()
        {
            int count = state[0];
            if (count == 0) return;
            WeighBlocks(count);
            for (int i = 0; i < at.Length; i++)
            {
                if (block[i] < 0) continue;
                var one = blocks[block[i]];
                Vector3 p = (next[i] - one.middle) * mass[i], r = blockRest[i];
                one.x += p * r.x; one.y += p * r.y; one.z += p * r.z;
                blocks[block[i]] = one;
            }
            for (int b = 0; b < count; b++)
            {
                var one = blocks[b];
                if (one.held != 0) continue;
                one.turn = Extract(one.x, one.y, one.z, one.turn, 6);
                blocks[b] = one;
            }
            for (int i = 0; i < at.Length; i++)
                if (block[i] >= 0) next[i] = blocks[block[i]].held != 0 ? at[i] : blocks[block[i]].middle + blocks[block[i]].turn * blockRest[i];
        }

        // What each block weighs, without what it has lost, and where its middle is now.
        void WeighBlocks(int count)
        {
            for (int b = 0; b < count; b++) { var one = blocks[b]; one.mass = 0f; one.middle = one.x = one.y = one.z = Vector3.zero; blocks[b] = one; }
            for (int i = 0; i < at.Length; i++)
            {
                if (block[i] < 0) continue;
                var one = blocks[block[i]];
                one.mass += mass[i];
                blocks[block[i]] = one;
            }
            for (int i = 0; i < at.Length; i++)
            {
                if (block[i] < 0) continue;
                var one = blocks[block[i]];
                one.middle += next[i] * (mass[i] / one.mass);
                blocks[block[i]] = one;
            }
        }

        // What hangs together, each a part of its own.
        void FindParts()
        {
            for (int i = 0; i < at.Length; i++) part[i] = -1;
            int count = 0;
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] >= 0 || Gone(i)) continue;
                int waiting = 0;
                queue[waiting++] = i;
                part[i] = count;
                for (int q = 0; q < waiting; q++)
                    for (int k = first[queue[q]]; k < first[queue[q] + 1]; k++)
                    {
                        int o = member[k];
                        if (joined[k] == 0 || part[o] >= 0 || Gone(o)) continue;
                        part[o] = count;
                        queue[waiting++] = o;
                    }
                count++;
            }
            state[2] = count;
        }

        bool IsFree(int i) => part[i] >= 0 && parts[part[i]].held == 0;

        // How each part as a whole moves and turns: by the speed it has, or by what this round has changed so far.
        void Measure(bool speeds)
        {
            int count = state[2];
            for (int p = 0; p < count; p++) parts[p] = default;
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0) continue;
                var one = parts[part[i]];
                Went(i, speeds, out var from, out var way);
                one.mass += mass[i];
                one.middle += from * mass[i];
                one.shift += way * mass[i];
                if (Fixed(i)) one.held = 1;
                parts[part[i]] = one;
            }
            for (int p = 0; p < count; p++) { var one = parts[p]; one.middle /= one.mass; one.shift /= one.mass; parts[p] = one; }
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0) continue;
                var one = parts[part[i]];
                Went(i, speeds, out var from, out var way);
                Vector3 r = from - one.middle;
                one.spin += Vector3.Cross(r, way - one.shift) * mass[i];
                one.along += new Vector3(r.y * r.y + r.z * r.z, r.x * r.x + r.z * r.z, r.x * r.x + r.y * r.y) * mass[i];
                one.across -= new Vector3(r.y * r.z, r.x * r.z, r.x * r.y) * mass[i];
                parts[part[i]] = one;
            }
            for (int p = 0; p < count; p++) { var one = parts[p]; one.spin = Turn(one); parts[p] = one; }
        }

        void Went(int i, bool speeds, out Vector3 from, out Vector3 way)
        {
            from = speeds ? at[i] : next[i];
            way = speeds ? speed[i] * time : next[i] - before[i];
        }

        // A thing that stands by itself does not sag or buckle under no more than its own weight, however it glows: each part is
        // drawn to the shape all of it has. (Points that know only those beside them would make a column of rubber.)
        void KeepWhole()
        {
            FitWhole();
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0 || Fixed(i)) continue;
                var one = parts[part[i]];
                next[i] += (one.middle + one.turn * (shape[i] - one.was) - next[i]) * Keeps;
            }
        }

        void FitWhole()
        {
            int count = state[2];
            for (int p = 0; p < count; p++) parts[p] = default;
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0) continue;
                var one = parts[part[i]];
                if (one.mass <= 0f) one.turn = lies[i];
                one.mass += mass[i];
                one.middle += next[i] * mass[i];
                one.was += shape[i] * mass[i];
                parts[part[i]] = one;
            }
            for (int p = 0; p < count; p++) { var one = parts[p]; one.middle /= one.mass; one.was /= one.mass; parts[p] = one; }
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0) continue;
                var one = parts[part[i]];
                Vector3 p = (next[i] - one.middle) * mass[i], r = shape[i] - one.was;
                one.x += p * r.x; one.y += p * r.y; one.z += p * r.z;
                parts[part[i]] = one;
            }
            for (int p = 0; p < count; p++) { var one = parts[p]; one.turn = Extract(one.x, one.y, one.z, one.turn, 6); parts[p] = one; }
            for (int i = 0; i < at.Length; i++) if (part[i] >= 0) lies[i] = parts[part[i]].turn;
        }

        // Where it was bent all the same, it slowly takes that shape for its own.
        void BendWhole()
        {
            next.CopyFrom(at);
            FitWhole();
            for (int i = 0; i < at.Length; i++)
            {
                if (part[i] < 0 || !Hot(i)) continue;
                var one = parts[part[i]];
                Vector3 off = Quaternion.Inverse(one.turn) * (at[i] - one.middle) - (shape[i] - one.was);
                float far = off.magnitude, more = far - (Yields * cell.magnitude);
                if (more > 0f) shape[i] += off * ((1f - Mathf.Exp(-time * Bends * flow * soft[i] * soft[i])) * more / far);
            }
        }

        // What a part does to itself neither moves nor turns the whole of it. (Only where nothing holds it: what is held leans on that.)
        void Stay()
        {
            Measure(false);
            for (int i = 0; i < at.Length; i++) if (IsFree(i)) next[i] -= parts[part[i]].Moves(next[i]);
        }

        // How far that much spin has turned it: its inertia the other way round.
        static Vector3 Turn(SoftPart one)
        {
            Vector3 a = one.along + Vector3.one * ((one.along.x + one.along.y + one.along.z) * 1e-3f + 1e-9f), o = one.across;
            Vector3 x = new Vector3 { x = a.x, y = o.z, z = o.y }, y = new Vector3 { x = o.z, y = a.y, z = o.x }, z = new Vector3 { x = o.y, y = o.x, z = a.z };
            Vector3 yz = Vector3.Cross(y, z), zx = Vector3.Cross(z, x), xy = Vector3.Cross(x, y);
            float size = Vector3.Dot(x, yz);
            return new Vector3(Vector3.Dot(yz, one.spin), Vector3.Dot(zx, one.spin), Vector3.Dot(xy, one.spin)) / size;
        }
    }
}
