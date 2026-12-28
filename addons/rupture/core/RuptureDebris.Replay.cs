// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture
{
    // Debris in a recording: what was thrown since it began is set aside, and thrown again as it plays.
    public partial class RuptureDebris
    {
        // Every piece as it was, to put back after a playback.
        sealed class Aside
        {
            public Vector3[] position, velocity, spin, size;
            public Quaternion[] rotation;
            public float[] groundY, left, gone, takes, born;
            public Vector2[] groundAt;
            public byte[] state, end, fromRest;
            public int[] kind;
            public int head, tail, alive;
        }

        Aside aside;

        // (Apart from Add, which would otherwise make room for this at every piece thrown, recorded or not.)
        static void Note(Thrown piece) =>
            RuptureRecorder.Threw(() =>
            {
                var d = Instance;
                if (d && piece.material) d.Add(piece);
            });

        /// <summary>How far the playback went on in this frame, s: the debris goes by that and not by the game's time. Not a number: there is no playback.</summary>
        internal static float ReplayStep { get; set; } = float.NaN;

        /// <summary>The middle of all the pieces there are (for the tests).</summary>
        internal static Vector3 Middle
        {
            get
            {
                Vector3 sum = Vector3.zero; int n = 0;
                for (int i = 0; instance && i < instance.state.Length; i++) if (instance.state[i] != Dead) { sum += instance.position[i]; n++; }
                return n > 0 ? sum / n : sum;
            }
        }

        /// <summary>Takes out of sight what was thrown after a time.</summary>
        internal static void SetAside(float since)
        {
            ReplayStep = 0f;
            var d = instance;
            if (!d || d.aside != null) return;
            d.aside = new Aside
            {
                position = d.position.ToArray(), velocity = d.velocity.ToArray(), spin = d.spin.ToArray(), size = d.size.ToArray(), rotation = d.rotation.ToArray(),
                groundY = d.groundY.ToArray(), left = d.left.ToArray(), gone = d.gone.ToArray(), takes = d.takes.ToArray(),
                state = d.state.ToArray(), end = d.end.ToArray(), fromRest = d.fromRest.ToArray(), born = (float[])d.born.Clone(), groundAt = (Vector2[])d.groundAt.Clone(),
                kind = (int[])d.kind.Clone(), head = d.head, tail = d.tail, alive = d.alive,
            };
            for (int i = 0; i < d.born.Length; i++) if (d.born[i] >= since) d.state[i] = Dead;
        }

        /// <summary>Puts everything back as it was.</summary>
        internal static void PutBack()
        {
            ReplayStep = float.NaN;
            var d = instance;
            if (!d || d.aside == null) return;
            var was = d.aside;
            d.aside = null;
            if (was.state.Length != d.state.Length) return;
            d.position.CopyFrom(was.position);
            d.velocity.CopyFrom(was.velocity);
            d.spin.CopyFrom(was.spin);
            d.size.CopyFrom(was.size);
            d.rotation.CopyFrom(was.rotation);
            d.groundY.CopyFrom(was.groundY); d.left.CopyFrom(was.left); d.gone.CopyFrom(was.gone); d.takes.CopyFrom(was.takes);
            d.state.CopyFrom(was.state); d.end.CopyFrom(was.end); d.fromRest.CopyFrom(was.fromRest);
            Array.Copy(was.born, d.born, d.born.Length);
            Array.Copy(was.groundAt, d.groundAt, d.groundAt.Length);
            Array.Copy(was.kind, d.kind, d.kind.Length);
            d.head = was.head; d.tail = was.tail; d.alive = was.alive;
        }
    }
}
