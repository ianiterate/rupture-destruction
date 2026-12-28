// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A flame, a furnace or a hot laser: whatever it reaches gets hot, and what gets hot loses strength, bends and in the
    /// end melts or gives way. Put it where it burns, or give it a <see cref="range"/> and it heats what stands in front of it.
    /// Switch the component off to put it out.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Heater")]
    [DefaultExecutionOrder(TurnOrder.Heater)]
    [HelpURL(Manual.Components + "RuptureHeater.md")]
    public class RuptureHeater : RuptureComponent, ITakesTurns
    {
        /// <summary>How hot it is, degrees C. Steel softens from 400, has nothing left at 900 and melts from 1400.</summary>
        [Min(0f), Tooltip("How hot it is, degrees C. Steel softens from 400, has nothing left at 900 and melts from 1400.")]
        public float temperature = 1200f;
        /// <summary>How far it reaches, m: all of its heat to half way, nothing at the edge.</summary>
        [Min(0.01f), Tooltip("How far it reaches, m: all of its heat to half way, nothing at the edge.")]
        public float radius = 1.5f;
        /// <summary>0: it burns where it is. More: a beam along its forward (blue) axis that heats the first thing it meets within this many metres.</summary>
        [Min(0f), Tooltip("0: it burns where it is. More: a beam along its forward (blue) axis that heats the first thing it meets within this many metres.")]
        public float range;
        /// <summary>How many times quicker than usual things get hot in it.</summary>
        [Min(0f), Tooltip("How many times quicker than usual things get hot in it.")]
        public float speed = 1f;
        /// <summary>With Range: what stops the beam.</summary>
        [Tooltip("With Range: what stops the beam.")]
        public LayerMask stoppedBy = ~0;

        /// <summary>Whether it reached anything in the last physics step.</summary>
        public bool Heating { get; private set; }

        /// <summary>The middle of its heat, world space: where it is, or where its beam ends.</summary>
        public Vector3 Point { get; private set; }

        /// <inheritdoc />
        public override string Hint => "In play it heats the baked buildings and the breakable and meltable objects it reaches.";

        /// <inheritdoc />
        public override string Status => Heating ? "Heating what it reaches" : "Nothing in reach";

        static readonly Turns<RuptureHeater> turns = new();
        int ITakesTurns.Place { get; set; }

        void OnEnable() { turns.Add(this); Point = transform.position; }

        void OnDisable() { turns.Remove(this); Heating = false; }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn() => Heating = FindPoint(out var at) && RuptureHeat.At(at, radius, temperature, Time.fixedDeltaTime * speed) > 0;

        /// <summary>Where its heat is now: where it stands, or what its beam meets. False when the beam meets nothing.</summary>
        /// <param name="at">World space.</param>
        /// <returns>Whether it heats anything there.</returns>
        public bool FindPoint(out Vector3 at)
        {
            Point = at = transform.position;
            if (range <= 0f) return true;
            var physics = Application.isPlaying ? RuptureWorld.Physics : gameObject.scene.GetPhysicsScene();
            bool met = physics.Raycast(at, transform.forward, out var hit, range, stoppedBy, QueryTriggerInteraction.Ignore);
            Point = at = met ? hit.point : at + transform.forward * range;
            return met;
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) FindPoint(out _);
            Gizmos.color = new Color(1f, 0.45f, 0.1f, enabled ? 0.9f : 0.3f);
            if (range > 0f) Gizmos.DrawLine(transform.position, Point);
            Gizmos.DrawWireSphere(Point, radius * 0.5f);
            Gizmos.color = new Color(1f, 0.45f, 0.1f, enabled ? 0.35f : 0.12f);
            Gizmos.DrawWireSphere(Point, radius);
        }
    }
}
