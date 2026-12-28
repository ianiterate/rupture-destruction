using UnityEngine;
using UnityEngine.InputSystem;

namespace Rupture.Showcase
{
    /// <summary>A dozer to drive through all of it, with the camera behind it.</summary>
    public sealed class TruckTool : HandTool
    {
        const float Between = 0.26f, Near = 5f;     // s, m

        static readonly Vector3 start = new(0f, 0.1f, -9.4f);

        /// <summary>What it weighs, kg.</summary>
        [Range(1500f, 60000f)]
        [Tooltip("What the dozer weighs, kg. It breaks things by its weight and speed, and loses the speed it gives away. Set when it comes again.")]
        public float mass = 18000f;
        /// <summary>How hard its engine pushes, kN.</summary>
        [Range(20f, 900f)]
        [Tooltip("How hard its engine pushes, kN.")]
        public float power = 170f;
        /// <summary>How fast it goes at most, m/s.</summary>
        [Range(4f, 40f)]
        [Tooltip("How fast it goes at most, m/s.")]
        public float topSpeed = 15f;
        /// <summary>What it drives over, m.</summary>
        [Range(0f, 1.5f)]
        [Tooltip("What is lower than this over the bottom of its hull is driven over, m. Set when it comes again.")]
        public float drivesOver = 0.35f;
        /// <summary>The space it clears over its hull, m.</summary>
        [Range(0f, 2f)]
        [Tooltip("The space it clears over its hull, m, so nothing it drives under is caught on it. Set when it comes again.")]
        public float headroom = 0.5f;

        Truck truck;
        float told;

        /// <inheritdoc />
        internal override string Title => "Dozer";

        /// <inheritdoc />
        internal override string Hint => "W A S D: drive. The whole hall is yours";

        /// <inheritdoc />
        private protected override string[] First => new[] { nameof(mass), nameof(power), nameof(topSpeed), nameof(drivesOver), nameof(headroom) };

        /// <inheritdoc />
        internal override void Point(in Aim aim)
        {
            if (!truck) truck = Truck.Put(transform, this, new Pose(In.transform.TransformPoint(start), In.transform.rotation));
            In.Common.Eye.Rides = truck.transform;
            truck.Drive(Keys.Along(Key.S, Key.W), Keys.Along(Key.A, Key.D), Time.fixedDeltaTime);
        }

        void OnEnable() => RuptureEvents.Struck += Rams;

        void OnDisable() => RuptureEvents.Struck -= Rams;

        // (Its blows are heard when it is the one that struck.)
        void Rams(Vector3 at, Vector3 velocity)
        {
            if (!truck || In.Common.Eye.Rides != truck.transform || Vector3.Distance(truck.transform.position, at) > Near || Time.unscaledTime - told < Between) return;
            told = Time.unscaledTime;
            In.Common.Sounds.Play("ram_impact", truck.transform.position, Mathf.Clamp(velocity.magnitude / 12f, 0.15f, 0.8f));
        }

        /// <inheritdoc />
        internal override void Away()
        {
            if (!truck) return;
            truck.Park();
            In.Common.Eye.Rides = null;
        }

        /// <inheritdoc />
        internal override void Clear()
        {
            if (!truck) return;
            In.Common.Eye.Rides = null;
            truck.gameObject.SetActive(false);
            Destroy(truck.gameObject);
            truck = null;
        }
    }
}
