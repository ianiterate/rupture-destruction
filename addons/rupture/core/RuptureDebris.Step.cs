// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Rupture
{
    public partial class RuptureDebris
    {
        [BurstCompile]
        struct Step : IJobParallelFor
        {
            public NativeArray<Vector3> position, velocity, spin;
            public NativeArray<Quaternion> rotation;
            public NativeArray<byte> state;
            public NativeArray<float> gone, left;
            [ReadOnly] public NativeArray<Vector3> size;
            [ReadOnly] public NativeArray<float> groundY, takes;
            [ReadOnly] public NativeArray<byte> end, fromRest;
            [WriteOnly] public NativeArray<Matrix4x4> matrix;
            public float dt, bounce, friction, gravity;

            public void Execute(int index)
            {
                int i = index;
                byte s = state[i];
                if (s == Dead) return;
                Vector3 p = position[i], v = velocity[i], dims = size[i];
                Quaternion q = rotation[i];
                float half = 0.5f * Mathf.Min(dims.x, Mathf.Min(dims.y, dims.z));
                if (s == Flying)
                {
                    v.y += gravity * dt;
                    p += v * dt;
                    Vector3 w = spin[i];
                    // Turn by its spin: q += 0.5 * (w as a quaternion) * q * dt, renormalised.
                    float qx = 0.5f * dt * (w.x * q.w + w.y * q.z - w.z * q.y), qy = 0.5f * dt * (w.y * q.w + w.z * q.x - w.x * q.z);
                    float qz = 0.5f * dt * (w.z * q.w + w.x * q.y - w.y * q.x), qw = -0.5f * dt * (w.x * q.x + w.y * q.y + w.z * q.z);
                    q = new Quaternion(q.x + qx, q.y + qy, q.z + qz, q.w + qw);
                    float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
                    q = new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
                    float floor = groundY[i] + half;
                    if (p.y < floor)
                    {
                        p.y = floor;
                        if (v.y < 0f) v.y = -v.y * bounce;
                        float slow = Mathf.Max(0f, 1f - friction * dt);
                        v.x *= slow; v.z *= slow;
                        w *= Mathf.Max(0f, 1f - 2f * friction * dt);
                        if (v.y < 0.6f && v.x * v.x + v.z * v.z < 0.04f) { v = Vector3.zero; w = Vector3.zero; s = Resting; }
                    }
                    spin[i] = w;
                }
                else if (s != Resting)
                {
                    float more = dt / takes[i], t = gone[i] + more;
                    gone[i] = t;
                    if (t >= 1f) s = Dead;
                    if (s == Sinking) p.y -= more * (Mathf.Max(dims.x, Mathf.Max(dims.y, dims.z)) + 0.05f);
                    else if (s == Shrinking) { p.y -= more * half; dims *= 1f - t; }
                }

                if (s == Resting || (s == Flying && fromRest[i] == 0)) left[i] -= dt;
                // (Not in the air: one whose time is over leaves where it lands.)
                if (s == Resting && left[i] <= 0f) s = end[i];
                position[i] = p; velocity[i] = v; rotation[i] = q; state[i] = s;
                // The piece's matrix: its turn, scaled along its own axes, at its place.
                float x2 = q.x + q.x, y2 = q.y + q.y, z2 = q.z + q.z;
                float xx = q.x * x2, yy = q.y * y2, zz = q.z * z2, xy = q.x * y2, xz = q.x * z2, yz = q.y * z2, wx = q.w * x2, wy = q.w * y2, wz = q.w * z2;
                Matrix4x4 o = default;
                o.m00 = (1f - (yy + zz)) * dims.x; o.m10 = (xy + wz) * dims.x; o.m20 = (xz - wy) * dims.x; o.m30 = 0f;
                o.m01 = (xy - wz) * dims.y; o.m11 = (1f - (xx + zz)) * dims.y; o.m21 = (yz + wx) * dims.y; o.m31 = 0f;
                o.m02 = (xz + wy) * dims.z; o.m12 = (yz - wx) * dims.z; o.m22 = (1f - (xx + yy)) * dims.z; o.m32 = 0f;
                o.m03 = p.x; o.m13 = p.y; o.m23 = p.z; o.m33 = 1f;
                matrix[i] = o;
            }
        }
    }
}
