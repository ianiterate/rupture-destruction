// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Rupture.Baked;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    // What it does with buildings and breakable objects: it breaks, weakens, loads and heats their parts. What comes down is theirs to say.
    public partial class RuptureField
    {
        const int Rest = 5;                     // physics steps from one look to the next at what is the same all the time

        static readonly Targets<IRuptureFieldTarget> targets = new();

        float covers;                           // s: the time that the look under way is for

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => targets.Clear();

        /// <summary>Make a target known to fields (call it in the target's OnEnable). Registering twice does nothing.</summary>
        /// <param name="target">The target.</param>
        public static void Register(IRuptureFieldTarget target) => targets.Add(target);

        /// <summary>Forget a target (call it in the target's OnDisable).</summary>
        /// <param name="target">The target.</param>
        public static void Unregister(IRuptureFieldTarget target) => targets.Remove(target);

        /// <summary>Another number each time it is fired: what it took of a part's strength it takes once.</summary>
        internal int Firing { get; private set; }

        /// <summary>Whether it does anything to the parts of what stands by themselves.</summary>
        internal bool HurtsParts => damage > 0f || weaken > 0f || temperature > HeatLimits.Cold;

        /// <summary>
        /// The damage it does at a place, J for every cubic metre there: for a game's own <see cref="IRuptureFieldTarget"/>, which
        /// adds it up each time it is asked and breaks when that is more than it can take.
        /// </summary>
        /// <param name="at">The place, world space.</param>
        /// <returns>J/m3, 0 where it does none.</returns>
        public float DamageAt(Vector3 at) => TryDose(at, out var dose) ? dose.damage : 0f;

        /// <summary>What it does at a place until its next look. False: nothing.</summary>
        internal bool TryDose(Vector3 at, out FieldDose dose)
        {
            dose = default;
            if (!Acting || !zone.Find(at, out var place)) return false;
            float share = Timing.Share(place.way, Age, covers);
            float fade = share > 0f ? Fade(at, place, Age) : 0f;
            if (fade <= 0f) return false;
            // (One that ends, or passes, gives all of its damage in the time that it is there; one that stays gives it every second.)
            float seconds = share * covers, all = Timing.Seconds(place.way);
            float part = float.IsPositiveInfinity(all) ? seconds : seconds / Mathf.Max(1e-6f, all);
            dose = new FieldDose(place, seconds, damage * 1000f * fade * part, Mathf.Clamp01(weaken * fade),
                temperature > HeatLimits.Cold ? Mathf.Lerp(HeatLimits.Cold, temperature, fade) : HeatLimits.Cold,
                hold ? Vector3.zero : Push(place) * (fade * seconds), waveSpeed > 0f);
            return true;
        }

        /// <summary>The share of its own weight that a part at a place carries on top, as long as this acts.</summary>
        internal float LoadAt(Vector3 at) =>
            load > 0f && Acting && zone.Find(at, out var place) && Timing.Share(place.way, Age, covers) > 0f ? load * Fade(at, place, Age) : 0f;

        /// <summary>Whether that changes while it acts: it is a wave, it is uneven, or it moves.</summary>
        internal bool Shifts => waveSpeed > 0f || noise > 0f || moved;

        /// <summary>Whether it can do anything within a ball in this look.</summary>
        internal bool Nears(Vector3 middle, float round) =>
            zone.Nears(middle, round, out float way) && (waveSpeed <= 0f || float.IsNaN(way) || Timing.IsBetween(way - round, way + round, Age, covers));

        /// <summary>Whether a place has cover from it.</summary>
        internal bool IsCovered(Vector3 at, Transform target) => shieldedBy.value != 0 && Cover.Between(zone.SourceOf(at), at, shieldedBy, target, null);

        /// <summary>Whether it moves something of this mass, kg, once it is loose.</summary>
        internal bool CanMove(float mass) => heaviest <= 0f || mass <= heaviest;

        /// <summary>
        /// Whether it is smaller than a part. Such a field may well be in the part and not in the middle of it: it is asked what it
        /// does where the part comes nearest to it, and does that to all of the part.
        /// </summary>
        /// <param name="round">How far the part's corners are from its middle, m.</param>
        internal bool IsSmallerThan(float round) => zone.Thin < round;

        /// <summary>The place in its inmost part that is nearest to a place (see <see cref="FieldZone.CoreAt"/>).</summary>
        internal Vector3 CoreAt(Vector3 at) => zone.CoreAt(at);

        /// <summary>The place of a box that is nearest to the inmost part of the field.</summary>
        internal Vector3 NearestOf(Bounds box) => box.ClosestPoint(zone.CoreAt(box.center));

        // One step of it on all that is no loose body.
        void Affect()
        {
            int every = waveSpeed > 0f ? 1 : Rest;
            if (steps % every != 0) return;
            covers = every * Time.fixedDeltaTime;
            using (ListPool<IRuptureFieldTarget>.Get(out var asked))
            {
                asked.AddRange(targets.All);
                foreach (var target in asked)
                    if (!Targets<IRuptureFieldTarget>.Gone(target) && Reaches(target.WorldBounds) && Touches(target)) target.InField(this);
            }

            if (temperature > HeatLimits.Cold) HeatOthers();
        }

        /// <summary>Whether it can do anything within a box in this look.</summary>
        internal bool Reaches(Bounds box) => Nears(box.center, box.extents.magnitude);

        bool Touches(object target) => target is not Component c || Affected.By(c.gameObject, affects, onlyTag);

        // (A building is heated part by part, with all else that is done to it. Anything else is as hot all over as it is nearest to the field.)
        void HeatOthers()
        {
            using (ListPool<IRuptureHeatTarget>.Get(out var asked))
            {
                asked.AddRange(RuptureHeat.Targets);
                foreach (var target in asked)
                {
                    if (target is BakedBuilding || Targets<IRuptureHeatTarget>.Gone(target) || !Reaches(target.WorldBounds) || !Touches(target)) continue;
                    var box = target.WorldBounds;
                    Vector3 at = NearestOf(box);
                    var whose = target is Component c ? c.transform : null;
                    if (!TryDose(at, out var dose) || IsCovered(at, whose)) continue;
                    target.Heated(box.center, Mathf.Max(0.1f, box.size.magnitude), dose.temperature, dose.seconds);
                }
            }
        }
    }
}
