// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    /// <summary>
    /// An explosion in one call: <c>RuptureBlast.At(point, energy)</c> breaks every
    /// <see cref="IRuptureBlastTarget"/> it reaches (baked buildings, breakable objects, a game's own) and
    /// throws loose bodies outward. For a single building, <see cref="Baked.BakedBuilding.Blast"/> does the
    /// same to that building alone.
    /// </summary>
    public static class RuptureBlast
    {
        /// <summary>The radius (m) a blast of this energy (J) reaches: about 3 m for a rocket's few megajoules.</summary>
        public static float RadiusFor(float energy) => Mathf.Clamp(0.6f * Mathf.Pow(Mathf.Max(energy, 1f) / 1e5f, 1f / 3f), 0.5f, 8f);

        const float ThrowsBeyond = 1.5f;   // loose things are thrown from further off than anything is broken: so many times the radius

        static Collider[] hits = new Collider[512];
        static readonly Targets<IRuptureBlastTarget> targets = new();
        static BlastFalloff falloff;   // of the blast under way

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { targets.Clear(); falloff = BlastFalloff.Quick; }

        /// <summary>Every target registered now: breakable objects, baked buildings and a game's own.</summary>
        public static IReadOnlyList<IRuptureBlastTarget> Targets => targets.All;

        /// <summary>Make a target known to blasts (call it in the target's OnEnable). Registering twice does nothing.</summary>
        /// <param name="target">The target.</param>
        public static void Register(IRuptureBlastTarget target) => targets.Add(target);

        /// <summary>Forget a target (call it in the target's OnDisable).</summary>
        /// <param name="target">The target.</param>
        public static void Unregister(IRuptureBlastTarget target) => targets.Remove(target);

        /// <summary>
        /// The energy of a blast that reaches a point: all of it at the centre, none at its radius. In between as the blast
        /// under way says (<see cref="BlastOptions.falloff"/>), for a target of a game's own to ask in its
        /// <see cref="IRuptureBlastTarget.Blasted"/>.
        /// </summary>
        /// <param name="energy">The blast's energy, J.</param>
        /// <param name="distance">How far the point is from its centre, m.</param>
        /// <param name="radius">How far it reaches, m.</param>
        /// <returns>J.</returns>
        public static float Share(float energy, float distance, float radius) => FieldFade.Weakened(energy, Mathf.Clamp01(1f - distance / radius), falloff);

        /// <summary>The speed a blow throws something with: a third of its energy goes into that, and it is never thrown faster than 14 m/s.</summary>
        /// <param name="energy">The blow's energy, J.</param>
        /// <param name="mass">What it throws weighs, kg.</param>
        /// <returns>m/s.</returns>
        public static float ThrowSpeed(float energy, float mass) => Mathf.Min(14f, Mathf.Sqrt(2f * 0.3f * energy / Mathf.Max(mass, 1f)));

        /// <summary>
        /// Set off a blast of <paramref name="energy"/> joules at <paramref name="point"/> (a hand grenade is
        /// about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ). Returns the mass it broke free, kg.
        /// </summary>
        public static float At(Vector3 point, float energy) => At(point, energy, null);

        /// <summary>
        /// The same, with options: a radius of its own, how it weakens with distance, layers that shield what is
        /// behind them, and which layers and tag it affects. Null options: the plain blast.
        /// </summary>
        /// <param name="point">The centre of the blast, world space.</param>
        /// <param name="energy">Its energy, J.</param>
        /// <param name="options">Its options, or null.</param>
        /// <returns>The mass it broke free, kg.</returns>
        public static float At(Vector3 point, float energy, BlastOptions options)
        {
            float radius = options != null && options.radius > 0f ? options.radius : RadiusFor(energy), freed = 0f;
            var was = falloff;
            falloff = options?.falloff ?? BlastFalloff.Quick;
            try { freed = Blast(point, energy, radius, options); }
            finally { falloff = was; }
            RuptureEvents.RaiseExploded(point, energy, radius);
            return freed;
        }

        static float Blast(Vector3 point, float energy, float radius, BlastOptions options)
        {
            float freed = 0f;
            // (Lists of its own: a blast can set off another, from a Broken handler.)
            using (ListPool<Rigidbody>.Get(out var loose))
            using (ListPool<IRuptureBlastTarget>.Get(out var asked))
            {
                // What was already loose before the blast (a building throws the pieces it frees itself).
                FindLoose(point, radius * ThrowsBeyond, options, loose);
                // Every target the blast reaches frees what it can. (Breaking one can switch it off: a copy is asked.)
                asked.AddRange(targets.All);
                foreach (var target in asked)
                    if (Reaches(point, radius, options, target)) freed += target.Blasted(point, energy, radius, loose);
                foreach (var body in loose)
                    if (body) Throw(body, point, energy, radius * ThrowsBeyond, options);
            }
            return freed;
        }

        static void FindLoose(Vector3 point, float radius, BlastOptions options, List<Rigidbody> loose)
        {
            using var once = HashSetPool<Rigidbody>.Get(out var seen);
            int n = RuptureWorld.Physics.AllInBall(point, radius, ref hits);
            for (int i = 0; i < n; i++)
            {
                var body = hits[i] ? hits[i].attachedRigidbody : null;
                if (!body || body.isKinematic || !seen.Add(body)) continue;
                if (options == null || (options.Allows(body.gameObject) && !Cover.Between(point, body.worldCenterOfMass, options.shieldedBy, null, body))) loose.Add(body);
            }
        }

        static bool Reaches(Vector3 point, float radius, BlastOptions options, IRuptureBlastTarget target)
        {
            if (Targets<IRuptureBlastTarget>.Gone(target)) return false;
            var box = target.WorldBounds;
            if (box.SqrDistance(point) >= radius * radius) return false;
            if (options == null || target is not Component c) return true;
            return options.Allows(c.gameObject)
                && !(Cover.Between(point, box.ClosestPoint(point), options.shieldedBy, c.transform, null) && Cover.Between(point, box.center, options.shieldedBy, c.transform, null));
        }

        // Loose things are thrown outward: a third of the energy, shared by closeness, capped as a building's pieces are.
        static void Throw(Rigidbody body, Vector3 point, float energy, float radius, BlastOptions options)
        {
            Vector3 away = body.worldCenterOfMass - point;
            float distance = Mathf.Max(away.magnitude, 0.2f);
            Vector3 push = (away / distance + Vector3.up * 0.3f).normalized;
            if (options != null && options.chaos > 0f) push = Vector3.Slerp(push, Dice.Shared.Direction(), options.chaos * 0.5f);
            body.AddForce(push * ThrowSpeed(Share(energy, distance, radius), body.mass), ForceMode.VelocityChange);
        }
    }
}
