// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Wind in a box: loose bodies inside it are pushed along the box's forward (Z) axis, with gusts. Put it
    /// over a place where rubble should drift, scale it to size and turn it to face where the wind blows. Dust and
    /// small debris go with it.
    /// Standing structure is not moved: only bodies that are loose.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Wind")]
    [DefaultExecutionOrder(TurnOrder.Air)]
    [HelpURL(Manual.Components + "RuptureWind.md")]
    public class RuptureWind : RuptureComponent, IAirflow, ITakesTurns
    {
        /// <summary>The box's size, in this object's own space.</summary>
        [Tooltip("The box's size, in this object's own space.")]
        public Vector3 size = new(10f, 6f, 10f);
        /// <summary>How hard it pushes: the speed it would give a body in one second, m/s2. Light and heavy bodies speed up alike.</summary>
        [Tooltip("How hard it pushes: the speed it would give a body in one second, m/s2. Light and heavy bodies speed up alike.")]
        public float strength = 6f;
        /// <summary>How much the push varies from place to place and moment to moment, 0 to 1.</summary>
        [Range(0f, 1f), Tooltip("How much the push varies from place to place and moment to moment, 0 to 1.")]
        public float gusts = 0.5f;
        /// <summary>How large a gust is, m.</summary>
        [Min(0.1f), Tooltip("How large a gust is, m.")]
        public float gustSize = 4f;
        /// <summary>How fast the gusts change.</summary>
        [Min(0f), Tooltip("How fast the gusts change.")]
        public float gustSpeed = 0.6f;
        /// <summary>Bodies heavier than this are left alone, kg. 0: none are.</summary>
        [Min(0f), Tooltip("Bodies heavier than this are left alone, kg. 0: none are.")]
        public float heaviest = 0f;
        /// <summary>Only bodies on these layers are pushed.</summary>
        [Tooltip("Only bodies on these layers are pushed.")]
        public LayerMask affects = ~0;

        /// <summary>Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).</summary>
        [Tooltip("Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris).")]
        public bool movesDust = true;

        /// <inheritdoc />
        public override string Hint => "It blows along the arrow in its box, and moves only what is loose: standing structure stays.";

        /// <inheritdoc />
        public override string Status => $"Pushing {Pushing} loose bodies";

        /// <summary>How many bodies it pushed in the last physics step.</summary>
        public int Pushing { get; private set; }

        readonly LooseBodies loose = new();

        static readonly Turns<RuptureWind> turns = new();
        int ITakesTurns.Place { get; set; }

        void OnEnable() { Airflow.Add(this); turns.Add(this); }

        void OnDisable() { Airflow.Remove(this); turns.Remove(this); }

        // The wind at a place, m/s2.
        Vector3 Blow(Vector3 at, float seconds)
        {
            Vector3 along = transform.forward, p = at / gustSize;
            float time = seconds * gustSpeed;
            float gust = FieldFade.Patch(p, time, gusts);
            // A little sideways too, so rubble does not march in a line.
            Vector3 side = Vector3.Cross(along, Vector3.up) * ((Mathf.PerlinNoise(p.z - time, p.x + 17.3f) - 0.5f) * gusts);
            return (along + side) * (strength * gust);
        }

        bool IAirflow.Push(Vector3 at, Vector3 velocity, float time, out Vector3 push)
        {
            push = Vector3.zero;
            if (!movesDust) return false;
            Vector3 p = transform.InverseTransformPoint(at);
            if (Mathf.Abs(p.x) > size.x * 0.5f || Mathf.Abs(p.y) > size.y * 0.5f || Mathf.Abs(p.z) > size.z * 0.5f) return false;
            push = Blow(at, time);
            return true;
        }

        void FixedUpdate() => turns.Take();

        void ITakesTurns.TakeTurn()
        {
            var t = transform;
            var pushed = loose.In(t.position, Vector3.Scale(size, t.lossyScale) * 0.5f, t.rotation, affects, heaviest);
            foreach (var body in pushed) body.AddForce(Blow(body.worldCenterOfMass, RuptureWorld.Now), ForceMode.Acceleration);
            Pushing = pushed.Count;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.4f, 0.75f, 1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * (size.z * 0.5f));
            Gizmos.DrawLine(Vector3.forward * (size.z * 0.5f), Vector3.forward * (size.z * 0.35f) + Vector3.right * (size.z * 0.06f));
            Gizmos.DrawLine(Vector3.forward * (size.z * 0.5f), Vector3.forward * (size.z * 0.35f) - Vector3.right * (size.z * 0.06f));
        }
    }
}
