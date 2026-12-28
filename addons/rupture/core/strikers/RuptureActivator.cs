// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using UnityEngine.Pool;

namespace Rupture
{
    /// <summary>
    /// A ball that sets off whatever breakable thing it reaches: move it through a scene (by hand, by
    /// animation, along a path) and breakable objects in it break, pieces that hold together come loose, and
    /// baked buildings lose the pieces inside it. For scripted destruction with no striker: a crack running up
    /// a wall, a monster's path, a timed demolition. A game's own breakable is set off through
    /// <see cref="IRuptureActivatorTarget"/>.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Activator")]
    [DefaultExecutionOrder(TurnOrder.Activator)]
    [HelpURL(Manual.Components + "RuptureActivator.md")]
    public class RuptureActivator : RuptureComponent, ITakesTurns
    {
        /// <inheritdoc />
        public override string Hint => "Breaks what its ball reaches, again and again while it moves: move it along the path that should come down.";

        /// <inheritdoc />
        public override string Status => $"{Freed:0} kg freed so far";

        /// <summary>How far it reaches, m.</summary>
        [Min(0.01f), Tooltip("How far it reaches, m.")]
        public float radius = 1f;
        /// <summary>The energy it strikes breakable objects with each time, J. Enough to break them: an object needs its Break Energy.</summary>
        [Min(0f), Tooltip("The energy it strikes breakable objects with each time, J. Enough to break them: an object needs its Break Energy.")]
        public float energy = 1e5f;
        /// <summary>What it frees is thrown with this velocity, in the activator's own space (Z is its forward).</summary>
        [Tooltip("What it frees is thrown with this velocity, in the activator's own space (Z is its forward).")]
        public Vector3 push;
        /// <summary>The time before it starts working, seconds.</summary>
        [Min(0f), Tooltip("The time before it starts working, seconds.")]
        public float delay;
        /// <summary>How often it works, seconds.</summary>
        [Min(0.02f), Tooltip("How often it works, seconds.")]
        public float every = 0.1f;
        /// <summary>Only things on these layers are set off.</summary>
        [Tooltip("Only things on these layers are set off.")]
        public LayerMask affects = ~0;

        /// <summary>The mass it has freed so far, kg.</summary>
        public float Freed { get; private set; }

        static readonly Turns<RuptureActivator> turns = new();
        int ITakesTurns.Place { get; set; }

        float next;
        int round;

        void OnEnable() { turns.Add(this); Begin(); }

        void OnDisable() => turns.Remove(this);

        void Begin()
        {
            round = RuptureWorld.Round;
            next = RuptureWorld.Now + delay;
        }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            // (The level is new again: so is its delay.)
            if (round != RuptureWorld.Round) Begin();
            if (RuptureWorld.Now < next) return;
            next = RuptureWorld.Now + every;
            Work();
        }

        /// <summary>Set off what it reaches, now (it does this by itself every <see cref="every"/> seconds while enabled).</summary>
        /// <returns>The mass freed, kg.</returns>
        public float Work()
        {
            Vector3 at = transform.position, velocity = transform.TransformDirection(push);
            float freed = 0f;
            // (A list of its own: breaking one can disable it, which changes the list of targets.)
            using (ListPool<IRuptureBlastTarget>.Get(out var asked))
            {
                asked.AddRange(RuptureBlast.Targets);
                foreach (var target in asked)
                {
                    if (target is not IRuptureActivatorTarget reached || Targets<IRuptureBlastTarget>.Gone(target)) continue;
                    if (target is Component c && !Affected.By(c.gameObject, affects)) continue;
                    if (target.WorldBounds.SqrDistance(at) < radius * radius) freed += reached.Reached(at, radius, velocity, energy);
                }
            }
            Freed += freed;
            return freed;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.6f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
