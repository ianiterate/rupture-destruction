// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Buffers;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The cracks of one thing as they are drawn: a ribbon along each line of its <see cref="CrackMap"/>, as wide as that is open.</summary>
    sealed class CrackLines : IDisposable
    {
        const float Step = 0.09f;       // m, between the bends of a crack that strays
        const int MostSteps = 6, MostCourses = 14;
        const float Course = 1f / 14f, Brick = 0.2f;       // m: where no layout says otherwise, as in Fracture.PlainBond

        /// <summary>How many corners there are. (The lists of them are longer: they have been used before.)</summary>
        internal int count;

        /// <summary>Two corners for each step along a line. Both lie on the line itself; the shader draws them apart.</summary>
        internal Vector3[] at, normals;

        /// <summary>The way to the side of the line, and which side a corner is on (1 or -1).</summary>
        internal Vector4[] across;

        /// <summary>How far each corner is from the line, m, and how far along the crack it is, m.</summary>
        internal Vector2[] wide;

        /// <summary>The corners of a line are those from <c>first[line]</c> up to <c>first[line + 1]</c>.</summary>
        internal int[] first;

        /// <summary>How far open both ends of each line were when they were made.</summary>
        float[] ends;

        /// <summary>Whether what they are in is seen through.</summary>
        internal bool clear;

        // Filled anew for each. (Only used in the main thread.)
        static readonly List<Vector3> points = new(), facing = new();
        static readonly List<Vector4> sideways = new();
        static readonly List<Vector2> widths = new();
        static readonly List<Vector3> bends = new();
        static readonly List<float> farAlong = new();

        /// <summary>How many lines are open.</summary>
        internal int Open { get; private set; }

        /// <summary>Makes them.</summary>
        /// <param name="map">The lines that can open.</param>
        /// <param name="ends">How far open both ends of each are.</param>
        /// <param name="style">How the material cracks.</param>
        /// <param name="salt">A number of its own, so that two of the same thing do not crack alike.</param>
        /// <param name="to">From the space of the map to the one they are drawn in.</param>
        /// <param name="up">The way up, in the space of the map: masonry has its courses across it.</param>
        /// <param name="lift">How far they lie outside what they are in, m.</param>
        /// <param name="before">The same cracks when they were less far open, made with the same of everything else: what has not opened since is taken from there.</param>
        internal static CrackLines Of(CrackMap map, float[] ends, CrackStyle style, uint salt, Matrix4x4 to, Vector3 up, float lift = 0f, CrackLines before = null)
        {
            points.Clear(); facing.Clear(); sideways.Clear(); widths.Clear();
            var lines = new CrackLines { first = new int[map.seams.Length + 1], clear = style.clear, ends = (float[])ends.Clone() };
            for (int s = 0; s < map.seams.Length; s++)
            {
                lines.first[s] = points.Count;
                if (Mathf.Max(ends[2 * s], ends[(2 * s) + 1]) <= 0f) continue;
                if (before != null && before.IsAsOpen(s, ends)) Copy(before, s);
                else Add(map, s, ends[2 * s], ends[(2 * s) + 1], style, salt, to, up, lift);
                lines.Open++;
            }

            lines.first[map.seams.Length] = lines.count = points.Count;
            lines.at = Kept(points); lines.normals = Kept(facing); lines.across = Kept(sideways); lines.wide = Kept(widths);
            return lines;
        }

        static T[] Kept<T>(List<T> from)
        {
            var to = ArrayPool<T>.Shared.Rent(from.Count);
            from.CopyTo(to);
            return to;
        }

        /// <summary>They are drawn no more: what they were kept in is used for others.</summary>
        public void Dispose()
        {
            if (at == null) return;
            ArrayPool<Vector3>.Shared.Return(at);
            ArrayPool<Vector3>.Shared.Return(normals);
            ArrayPool<Vector4>.Shared.Return(across);
            ArrayPool<Vector2>.Shared.Return(wide);
            at = normals = null;
            across = null;
            wide = null;
            count = 0;
        }

#pragma warning disable S1244 // Exact on purpose: what is not worked out anew must look just as if it were.
        bool IsAsOpen(int s, float[] now) => ends[2 * s] == now[2 * s] && ends[(2 * s) + 1] == now[(2 * s) + 1];
#pragma warning restore S1244

        static void Copy(CrackLines from, int s)
        {
            for (int i = from.first[s]; i < from.first[s + 1]; i++)
            {
                points.Add(from.at[i]); facing.Add(from.normals[i]); sideways.Add(from.across[i]); widths.Add(from.wide[i]);
            }
        }

        static void Add(CrackMap map, int s, float open, float openThere, CrackStyle style, uint salt, Matrix4x4 to, Vector3 up, float lift)
        {
            var seam = map.seams[s];
            Vector3 off = seam.normal * lift, from = map.at[seam.from] + off, there = map.at[seam.to] + off;
            bends.Clear();
            if (!style.steps || !Climb(from, there, seam.normal, up)) Stray(from, there, seam.normal, style, (uint)s, salt);
            farAlong.Clear();
            float length = 0f;
            for (int i = 0; i < bends.Count; i++)
            {
                if (i > 0) length += Vector3.Distance(bends[i - 1], bends[i]);
                farAlong.Add(length);
            }

            // One that stops on the way runs out in a point there.
            float start = open < 0f ? length * open / (open - openThere) : 0f, end = openThere < 0f ? length * open / (open - openThere) : length;
            float along = CrackSpread.Any((uint)s, salt + 1) * 10f;
            Vector3 normal = to.MultiplyVector(seam.normal).normalized;
            for (int i = 0; i < bends.Count; i++)
            {
                float far = farAlong[i];
                if (i + 1 < bends.Count && farAlong[i + 1] <= start) continue;
                Vector3 place = bends[i];
                if (far < start) { place = Vector3.Lerp(bends[i], bends[i + 1], (start - far) / (farAlong[i + 1] - far)); far = start; }
                bool last = far >= end;
                if (last && i > 0 && far > end) { place = Vector3.Lerp(bends[i - 1], bends[i], (end - farAlong[i - 1]) / (far - farAlong[i - 1])); far = end; }
                Vector3 across = to.MultiplyVector(Vector3.Cross(seam.normal, bends[Mathf.Min(bends.Count - 1, i + 1)] - bends[Mathf.Max(0, i - 1)])).normalized;
                float half = Mathf.Clamp01(Mathf.Lerp(open, openThere, far / Mathf.Max(length, 1e-5f))) * style.widest * 0.5f;
                place = to.MultiplyPoint3x4(place);
                for (int k = 1; k >= -1; k -= 2)
                {
                    points.Add(place); facing.Add(normal); sideways.Add(new Vector4(across.x, across.y, across.z, k)); widths.Add(new Vector2(half, along + far));
                }

                if (last) break;
            }
        }

        // From one end to the other, a little to one side or the other on the way.
        static void Stray(Vector3 from, Vector3 there, Vector3 normal, CrackStyle style, uint seam, uint salt)
        {
            Vector3 way = there - from;
            float length = way.magnitude;
            Vector3 side = Vector3.Cross(normal, way).normalized;
            int steps = style.strays > 0f ? Mathf.Clamp(Mathf.CeilToInt(length / Step), 1, MostSteps) : 1;
            for (int i = 0; i <= steps; i++)
            {
                // (Its ends stay where they are: other lines meet it there.)
                float off = i == 0 || i == steps ? 0f : (CrackSpread.Any((seam * 8) + (uint)i, salt) - 0.5f) * 2f * style.strays * length;
                bends.Add(from + (way * (i / (float)steps)) + (side * off));
            }
        }

        // Up the wall along the mortar: a course up where two bricks meet, along the bed to where the next two do, and up again.
        // False: it lies flat, there are no courses to climb.
        static bool Climb(Vector3 from, Vector3 there, Vector3 normal, Vector3 up)
        {
            Vector3 along = Vector3.Cross(up, normal);
            if (along.sqrMagnitude < 0.25f) return false;
            along.Normalize();
            Vector3 rise = Vector3.Cross(normal, along);
            if (Vector3.Dot(rise, up) < 0f) rise = -rise;
            bool down = Vector3.Dot(there - from, rise) < 0f;
            if (down) (from, there) = (there, from);
            float low = Vector3.Dot(from, rise), high = Vector3.Dot(there, rise), left = Vector3.Dot(from, along), right = Vector3.Dot(there, along);
            int first = Mathf.FloorToInt(low / Course), last = Mathf.CeilToInt(high / Course) - 1, every = 1 + ((last - first) / MostCourses);
            Vector3 origin = from - (rise * low) - (along * left);
            float at = left;
            bends.Add(from);
            for (int c = first; c <= last; c += every)
            {
                float bottom = Mathf.Max(low, c * Course), top = Mathf.Min(high, (c + every) * Course), t = Mathf.InverseLerp(low, high, (bottom + top) * 0.5f);
                float shift = (c & 1) == 0 ? 0f : 0.5f;
                float joint = (Mathf.Round((Mathf.Lerp(left, right, t) / Brick) - shift) + shift) * Brick;
                joint = Mathf.Clamp(joint, Mathf.Min(left, right), Mathf.Max(left, right));
                if (Mathf.Abs(joint - at) > 1e-4f) Put(joint, bottom);
                at = joint;
                Put(joint, top);
            }

            if (Mathf.Abs(right - at) > 1e-4f) bends.Add(there);
            if (down) bends.Reverse();
            return bends.Count > 1;

            void Put(float x, float y) => bends.Add(origin + (along * x) + (rise * y));
        }
    }
}
