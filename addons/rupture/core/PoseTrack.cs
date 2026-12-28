// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Where something was, moment by moment. What lies still takes no room: only a change of place is kept.</summary>
    sealed class PoseTrack
    {
        /// <summary>A place in the world.</summary>
        public struct Pose
        {
            public Vector3 position, scale;
            public Quaternion rotation;

            /// <summary>Where a transform is now.</summary>
            public static Pose Of(Transform t)
            {
                t.GetPositionAndRotation(out var p, out var r);
                return new Pose { position = p, rotation = r, scale = t.localScale };
            }

            public readonly Matrix4x4 Matrix => Matrix4x4.TRS(position, rotation, scale);

            public readonly bool Alike(Pose other) =>
                (position - other.position).sqrMagnitude < 1e-10f && (scale - other.scale).sqrMagnitude < 1e-10f && Mathf.Abs(Quaternion.Dot(rotation, other.rotation)) > 0.9999999f;
        }

        readonly List<(float time, Pose pose)> keys = new();
        float stillUntil;

        /// <summary>The time of its last change of place, or since when it has lain still.</summary>
        public float Last => Mathf.Max(stillUntil, keys.Count > 0 ? keys[^1].time : 0f);

        /// <summary>Notes where it is. Times go up.</summary>
        public void Add(float time, Pose pose)
        {
            if (keys.Count > 0)
            {
                var (was, last) = keys[^1];
                if (time <= was) return;
                if (last.Alike(pose)) { stillUntil = time; return; }
                // It lay still until the time before this one, and only then moved.
                if (stillUntil > was) keys.Add((stillUntil, last));
            }
            keys.Add((time, pose));
            stillUntil = time;
        }

        /// <summary>Where it was: between two notes, in between; before the first and after the last, there.</summary>
        public Pose At(float time)
        {
            int low = 0, high = keys.Count - 1;
            if (high < 0) return new Pose { rotation = Quaternion.identity, scale = Vector3.one };
            if (time <= keys[0].time) return keys[0].pose;
            if (time >= keys[high].time) return keys[high].pose;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (keys[middle].time <= time) low = middle;
                else high = middle;
            }
            var (from, a) = keys[low];
            var (to, b) = keys[high];
            float f = (time - from) / Mathf.Max(1e-6f, to - from);
            return new Pose { position = Vector3.Lerp(a.position, b.position, f), rotation = Quaternion.Slerp(a.rotation, b.rotation, f),
                scale = Vector3.Lerp(a.scale, b.scale, f) };
        }

        /// <summary>Forgets what came before a time, except where it was then.</summary>
        public void ForgetBefore(float time)
        {
            int gone = 0;
            while (gone + 1 < keys.Count && keys[gone + 1].time <= time) gone++;
            if (gone > 0) keys.RemoveRange(0, gone);
        }
    }
}
