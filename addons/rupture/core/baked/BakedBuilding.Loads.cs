// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Baked
{
    // What it carries: how near it is to giving way, what comes down on it from outside, and how hot it is.
    public partial class BakedBuilding
    {
        /// <summary>How near the building's most loaded storey is to giving way: 0 untouched, 1 and it goes. (As of the last blow.)</summary>
        public float Stress => IsReady ? strains.stress : 0f;
        /// <summary>The height of that storey in the world, m.</summary>
        public float StressHeight => IsReady ? strains.stressHeight : 0f;

        /// <summary>
        /// Something heavy has come down on the building at a point (another building's falling part does this by
        /// itself): its weight bears on the storeys under that point for the next second and a half, as the
        /// building's own falling parts do. A storey that cannot take it gives way.
        /// </summary>
        /// <param name="point">Where, world space.</param>
        /// <param name="weight">kg.</param>
        public void Loaded(Vector3 point, float weight) => Loaded(point, weight, Vector3.zero);

        /// <summary>
        /// Something heavy has come against the building and pushes it as well: for the next second and a half the push turns
        /// every storey below the point over, away from the blow, the more the higher it is above that storey. A storey tips
        /// when the middle of its load leaves what holds it up. <see cref="pushShare"/> says how much of the push counts.
        /// </summary>
        /// <param name="point">Where, world space.</param>
        /// <param name="weight">What bears down on it there, kg (0: it only pushes).</param>
        /// <param name="push">Which way and how hard, N, world space; its level part counts. For a blow: the momentum it takes, kg m/s, over <see cref="BlowTime"/>.</param>
        public void Loaded(Vector3 point, float weight, Vector3 push)
        {
            if (!IsReady) return;
            LoadedBy?.Invoke(point, weight);
            pushes.Press(point, weight, push);
        }

        /// <summary>Called when something heavy comes down on the building (see <see cref="Loaded(Vector3, float)"/>): the point and the weight, kg.</summary>
        public event System.Action<Vector3, float> LoadedBy;

        /// <summary>
        /// The time over which a blow counts, s: about as long as a building this tall takes to start going over, 0.8 s for
        /// 18 m. A blow is over long before that; what counts is the momentum it leaves. So one that takes so much momentum
        /// (kg m/s) pushes like that momentum divided by this time: hand that to <see cref="Loaded(Vector3, float, Vector3)"/>.
        /// </summary>
        // (Spread over sqrt(2 height / 3 gravity) a blow topples a solid block by its moment just when it would by its energy.
        // A building gives a little at its foot, where a solid block does not: it needs somewhat less.)
        public float BlowTime => structure ? 0.7f * Mathf.Sqrt(2f * structure.bounds.size.y / (3f * Pull)) : 1f;

        // How hard the level pulls down, m/s2: what turns N into the kg everything else here is in.
        internal static float Pull => Mathf.Max(0.1f, Physics.gravity.magnitude);

        /// <summary>
        /// How much the standing part nearest to a point carries, as a share of the most it can: over 1 it is wearing
        /// down. 0 while <see cref="strain"/> is off, and in the first moments of the scene.
        /// </summary>
        /// <param name="point">World space.</param>
        /// <returns>The share.</returns>
        public float StrainAt(Vector3 point) => IsReady ? strainer.Near(point) : 0f;

        /// <summary>Raised when a part starts to crack under more than it can carry: the building, where, and how much it carries as a share of what it can. For creaks and warnings; it gives way soon after unless the load goes.</summary>
        public event System.Action<BakedBuilding, Vector3, float> Strained;

        internal void TellStrained(Vector3 at, float share) => Strained?.Invoke(this, at, share);

        /// <summary>Raised when a beam, a floor or a deck snaps: the building, and where.</summary>
        public event System.Action<BakedBuilding, Vector3> Snapped;

        internal void TellSnapped(Vector3 at) => Snapped?.Invoke(this, at);

        /// <summary>The hottest part of it, degrees C.</summary>
        public float Hottest => IsReady ? heater.hottest : HeatLimits.Cold;

        /// <summary>How hot the standing part nearest to a point is, degrees C.</summary>
        /// <param name="point">World space.</param>
        /// <returns>20 where nothing has warmed it.</returns>
        public float TemperatureAt(Vector3 point) => IsReady ? heater.HeatAt(point) : HeatLimits.Cold;
    }
}
