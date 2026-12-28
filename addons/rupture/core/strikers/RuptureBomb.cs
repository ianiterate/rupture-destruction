// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A bomb: put it where the blast should be and call <see cref="Explode"/> (or tick Explode At Start). It
    /// goes off after its delay, breaking every breakable its blast reaches and throwing loose bodies outward,
    /// with the options chosen here: shielding walls, falloff, layers and tag. The same as
    /// <see cref="RuptureBlast.At(Vector3, float, BlastOptions)"/>, as a component with a gizmo.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Bomb")]
    [DefaultExecutionOrder(TurnOrder.Bomb)]
    [HelpURL(Manual.Components + "RuptureBomb.md")]
    public class RuptureBomb : RuptureComponent, ITakesTurns
    {
        /// <inheritdoc />
        public override string Hint => "Goes off when Explode is called, or by itself with Explode At Start. The sphere in the scene view is how far it reaches.";

        /// <inheritdoc />
        public override string Status => Burning ? "Its fuse burns" : "Waiting";

        /// <summary>The blast's energy, J: a hand grenade is about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ.</summary>
        [Min(0f), Tooltip("The blast's energy, J: a hand grenade is about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ.")]
        public float energy = 2e6f;
        /// <summary>The time between Explode and the blast, seconds. It is counted in physics steps, so the blast comes in the same step whatever the frame rate.</summary>
        [Min(0f), Tooltip("The time between Explode and the blast, seconds. It is counted in physics steps, so the blast comes in the same step whatever the frame rate.")]
        public float delay;
        /// <summary>Explode as the scene starts (after the delay).</summary>
        [Tooltip("Explode as the scene starts (after the delay).")]
        public bool explodeAtStart;
        /// <summary>Remove this object once it has gone off.</summary>
        [Tooltip("Remove this object once it has gone off.")]
        public bool removeAfter;
        /// <summary>Radius, falloff, shielding and filters.</summary>
        [Tooltip("Radius, falloff, shielding and filters.")]
        public BlastOptions options = new();

        /// <summary>Raised when it goes off: the bomb, and the mass it broke free, kg.</summary>
        public event System.Action<RuptureBomb, float> Exploded;

        /// <summary>How far its blast reaches, m.</summary>
        public float Radius => options != null && options.radius > 0f ? options.radius : RuptureBlast.RadiusFor(energy);

        /// <summary>Whether its fuse burns: it has been set off, and its <see cref="delay"/> is not over yet.</summary>
        public bool Burning => fuse > 0f;

        static readonly Turns<RuptureBomb> turns = new();
        int ITakesTurns.Place { get; set; }

        float fuse;   // the time left, s

        void OnEnable() => turns.Add(this);

        void OnDisable() { turns.Remove(this); fuse = 0f; }

        void Start() { if (explodeAtStart) Explode(); }

        /// <summary>
        /// Set it off: the blast comes after <see cref="delay"/>. While its fuse burns already, nothing happens. Switching the
        /// component off puts the fuse out; one that is lit while the component is off burns from when it is switched on.
        /// </summary>
        public void Explode()
        {
            if (Burning) return;
            if (delay > 0f) fuse = delay;
            else Blast();
        }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            if (!Burning) return;
            fuse -= Time.fixedDeltaTime;
            // (The last step is the nearest one: a delay of a whole number of steps takes that many.)
            if (fuse > Time.fixedDeltaTime * 0.5f) return;
            fuse = 0f;
            Blast();
        }

        void Blast()
        {
            float freed = RuptureBlast.At(transform.position, energy, options);
            Exploded?.Invoke(this, freed);
            if (removeAfter) Destroy(gameObject);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, Radius);
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, Radius * 1.5f);
        }
    }
}
