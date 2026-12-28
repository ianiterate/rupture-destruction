// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A whirlwind: loose bodies inside its column are swung round its upright (Y) axis, drawn in towards it
    /// and lifted. Put it where a twister should stand, or move it through rubble. Standing structure is not
    /// moved: only bodies that are loose, dust and small debris.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Vortex")]
    [DefaultExecutionOrder(TurnOrder.Air)]
    [HelpURL(Manual.Components + "RuptureVortex.md")]
    public class RuptureVortex : RuptureComponent, IAirflow, ITakesTurns
    {
        /// <summary>How wide the column is, m (its radius).</summary>
        [Min(0.1f), Tooltip("How wide the column is, m (its radius).")]
        public float radius = 6f;
        /// <summary>How tall the column is from this object upward, m.</summary>
        [Min(0.1f), Tooltip("How tall the column is from this object upward, m.")]
        public float height = 12f;
        /// <summary>How fast it swings bodies round, m/s at the edge of the eye. Negative: the other way.</summary>
        [Tooltip("How fast it swings bodies round, m/s at the edge of the eye. Negative: the other way.")]
        public float swirl = 10f;
        /// <summary>How hard it draws bodies in towards its axis, m/s2.</summary>
        [Tooltip("How hard it draws bodies in towards its axis, m/s2.")]
        public float pull = 8f;
        /// <summary>How hard it lifts, m/s2 (gravity is 9.8).</summary>
        [Tooltip("How hard it lifts, m/s2 (gravity is 9.8).")]
        public float lift = 12f;
        /// <summary>The calm middle, m (its radius): inside it bodies are not drawn in further.</summary>
        [Min(0f), Tooltip("The calm middle, m (its radius): inside it bodies are not drawn in further.")]
        public float eye = 1f;
        /// <summary>Bodies heavier than this are left alone, kg. 0: none are.</summary>
        [Min(0f), Tooltip("Bodies heavier than this are left alone, kg. 0: none are.")]
        public float heaviest = 0f;
        /// <summary>Only bodies on these layers are moved.</summary>
        [Tooltip("Only bodies on these layers are moved.")]
        public LayerMask affects = ~0;

        /// <summary>Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).</summary>
        [Tooltip("Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).")]
        public bool movesDust = true;

        /// <inheritdoc />
        public override string Hint => "It moves only what is loose: stand it where rubble will lie, or move it through some.";

        /// <inheritdoc />
        public override string Status => $"Holding {Holding} loose bodies";

        /// <summary>How many bodies it moved in the last physics step.</summary>
        public int Holding { get; private set; }

        readonly LooseBodies loose = new();

        static readonly Turns<RuptureVortex> turns = new();
        int ITakesTurns.Place { get; set; }

        void OnEnable() { Airflow.Add(this); turns.Add(this); }

        void OnDisable() { Airflow.Remove(this); turns.Remove(this); }

        // What it does to something at a place, m/s2. False: that is outside the column.
        bool Swing(Vector3 at, Vector3 velocity, out Vector3 push)
        {
            push = Vector3.zero;
            Vector3 up = transform.up, from = at - transform.position;
            float along = Vector3.Dot(from, up);
            Vector3 across = from - up * along;
            float d = across.magnitude;
            if (d > radius || along < -0.5f || along > height) return false;
            Vector3 outward = d > 1e-4f ? across / d : Vector3.zero;
            Vector3 round = Vector3.Cross(up, outward);
            // Strongest near the axis, nothing at the rim.
            float hold = 1f - d / radius;
            // It is steered towards the speed of the wind round the axis, not pushed without end.
            Vector3 want = round * (swirl * Mathf.Max(hold, 0.2f));
            Vector3 steer = (want - Vector3.ProjectOnPlane(velocity, up)) * 2f;
            Vector3 inward = d > eye ? -outward * (pull * hold) : Vector3.zero;
            // It lifts all it holds alike, fading only in the outer third: scaled by the hold, rubble at the rim would never leave the ground.
            float rise = along < height * 0.9f ? lift * Mathf.Clamp01(hold * 3f) : 0f;
            push = steer * Mathf.Clamp01(hold * 3f) + inward + up * rise;
            return true;
        }

        bool IAirflow.Push(Vector3 at, Vector3 velocity, float time, out Vector3 push)
        {
            push = Vector3.zero;
            return movesDust && Swing(at, velocity, out push);
        }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            var t = transform;
            Vector3 up = t.up, foot = t.position;
            // A box round the column; what lies outside the column itself is left out below.
            Holding = 0;
            foreach (var body in loose.In(foot + up * (height * 0.5f), new Vector3(radius, height * 0.5f, radius), t.rotation, affects, heaviest))
            {
                if (!Swing(body.worldCenterOfMass, body.linearVelocity, out var push)) continue;
                Holding++;
                body.AddForce(push, ForceMode.Acceleration);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.4f, 0.75f, 1f, 0.9f);
            ZoneLines.Column(radius, height);
        }
    }
}
