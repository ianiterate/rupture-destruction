using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// A solid turned round its upright axis from a profile: a column, a vase, a saw blade. From the middle of its foot, up its outside and back
    /// to its axis: for each ring its height (x), its radius (y), and its outline (z): 0 round, 1 square, 2 fluted.
    /// </summary>
    sealed class Turned
    {
        const float Sharp = 0.8f;       // the cosine between two bands of the profile: less and the edge between them is seen
        const float Deep = 0.035f;      // m: a flute
        const int Flutes = 20;

        readonly Vector3[] profile;
        readonly int around;

        /// <summary>Initializes a new instance of the <see cref="Turned"/> class.</summary>
        /// <param name="profile">Its outline.</param>
        /// <param name="around">How many sides it has.</param>
        internal Turned(Vector3[] profile, int around) => (this.profile, this.around) = (profile, around);

        /// <summary>Adds it to a mesh.</summary>
        /// <param name="to">The mesh.</param>
        /// <param name="at">Where its foot is, and which way its axis goes.</param>
        internal void Into(MeshMaker to, Pose at)
        {
            float along = 0f;
            for (int band = 0; band + 1 < profile.Length; band++)
            {
                float next = along + new Vector2(profile[band + 1].x - profile[band].x, profile[band + 1].y - profile[band].y).magnitude;
                int low = Ring(to, at, band, band, along), high = Ring(to, at, band + 1, band, next);
                along = next;
                for (int i = 0; i < around; i++)
                {
                    if (profile[band].y > 0f) to.Tri(low + i, high + i, low + i + 1);
                    if (profile[band + 1].y > 0f) to.Tri(low + i + 1, high + i, high + i + 1);
                }
            }
        }

        // One ring of points for one of the two bands it is between. Returns where it starts.
        int Ring(MeshMaker to, Pose at, int ring, int band, float along)
        {
            int start = to.Count;
            float wide = Math.Max(profile[band].y, profile[band + 1].y);
            for (int i = 0; i <= around; i++)
            {
                float a = i % around * Mathf.PI * 2f / around;      // (the last is the first again, exactly)
                to.Put(at.At(At(ring, a)), at.rotation * Side(ring, band, a), new Vector2(i * Mathf.PI * 2f / around * wide, along));
            }

            return start;
        }

        Vector3 At(int ring, float a)
        {
            float radius = Radius(ring, a);
            return new Vector3(Mathf.Cos(a) * radius, profile[ring].x, Mathf.Sin(a) * radius);
        }

        float Radius(int ring, float a) => profile[ring].z switch
        {
            1f => profile[ring].y / Mathf.Max(Mathf.Abs(Mathf.Cos(a)), Mathf.Abs(Mathf.Sin(a))),
            2f => profile[ring].y - Deep * 0.5f * (1f + Mathf.Cos(a * Flutes)),
            _ => profile[ring].y,
        };

        // Smooth over to the next band where the profile hardly turns; an edge where it does.
        Vector3 Side(int ring, int band, float a)
        {
            var own = Side(band, a);
            int other = ring == band ? band - 1 : band + 1;
            if (other < 0 || other + 1 >= profile.Length) return own;
            var next = Side(other, a);
            return Vector3.Dot(own, next) > Sharp ? (own + next).normalized : own;
        }

        Vector3 Side(int band, float a)
        {
            const float Near = 1e-3f;
            // (A square's corner is seen from its own side.)
            if (profile[band].z is 1f && profile[band + 1].z is 1f && Mathf.Abs(profile[band].x - profile[band + 1].x) > Near)
            {
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                return Mathf.Abs(cos) >= Mathf.Abs(sin) ? new Vector3(Mathf.Sign(cos), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(sin));
            }

            int wide = profile[band].y > profile[band + 1].y ? band : band + 1;
            Vector3 up = At(band + 1, a) - At(band, a), round = At(wide, a + Near) - At(wide, a - Near);
            // (Both are small: made as long as 1 first, so that nothing is lost.)
            return Vector3.Cross(up.normalized, (round / (2f * Near)).normalized).normalized;
        }

        /// <summary>A shape without hollows round a profile, with few enough sides to be struck.</summary>
        /// <param name="profile">The profile.</param>
        /// <param name="around">How many sides.</param>
        internal static Mesh Hull(Vector3[] profile, int around = 14)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (var one in profile)
            {
                low = Mathf.Min(low, one.x);
                high = Mathf.Max(high, one.x);
            }

            var made = new MeshMaker();
            var line = new System.Collections.Generic.List<Vector3> { new(low, 0f, 0f) };
            // The outermost of the profile from its foot up: a step goes to whatever turns least inward.
            float at = low - 1e-4f, wide = 0f;
            foreach (var one in profile) if (one.x <= low + 1e-4f) wide = Mathf.Max(wide, one.y);
            line.Add(new Vector3(low, wide, 0f));
            while (at < high - 1e-4f)
            {
                Vector3 best = default;
                float steepest = float.NegativeInfinity;
                foreach (var one in profile)
                {
                    if (one.x <= line[^1].x + 1e-4f) continue;
                    float out_ = (one.y - line[^1].y) / (one.x - line[^1].x);
                    if (out_ > steepest || (out_ >= steepest && one.x > best.x)) (steepest, best) = (out_, new Vector3(one.x, one.y, 0f));
                }

                if (float.IsNegativeInfinity(steepest)) break;
                line.Add(best);
                at = best.x;
            }

            line.Add(new Vector3(high, 0f, 0f));
            new Turned(line.ToArray(), around).Into(made, Pose.identity);
            return made.Make("Hull");
        }
    }
}
