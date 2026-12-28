// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What Rupture reports, for effects (debris, dust, sparks, sound) and game rules. Hook these up once;
    /// every Rupture component raises them.
    /// </summary>
    public static class RuptureEvents
    {
        /// <summary>Something broke: where, the energy of the blow, its material (may be null), and the volume that broke.</summary>
        public static event System.Action<Vector3, float, RuptureMaterial, float> Fractured;
        /// <summary>A blast went off: where, its energy, and its radius.</summary>
        public static event System.Action<Vector3, float, float> Exploded;

        /// <summary>A physical striker broke into something: where, and the striker's velocity as it struck.</summary>
        public static event System.Action<Vector3, Vector3> Struck;

        // (A play in the Editor may begin with what the last one left: its listeners are gone, and would still be called.)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Fractured = null; Exploded = null; Struck = null; }

        /// <summary>For a game's own breakables (an <see cref="IRuptureTarget"/> may raise it too).</summary>
        public static void RaiseStruck(Vector3 at, Vector3 velocity) => Struck?.Invoke(at, velocity);
        internal static void RaiseFractured(Vector3 at, float energy, RuptureMaterial m, float volume) => Fractured?.Invoke(at, energy, m, volume);
        internal static void RaiseExploded(Vector3 at, float energy, float radius) => Exploded?.Invoke(at, energy, radius);
    }
}
